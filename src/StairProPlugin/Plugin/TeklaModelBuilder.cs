using System;
using System.Collections.Generic;
using System.Globalization;
using StairCore.Engines;
using StairCore.Math3D;
using StairCore.Models;
using StairCore.Output;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Model;
using TPoint = Tekla.Structures.Geometry3d.Point;
using TAssembly = Tekla.Structures.Model.Assembly;

namespace StairProPlugin.Plugin
{
    /// <summary>
    /// Tum Beam, ContourPlate (Sac Sasi, Bayrak/Oturma Saci, Ust Kaplama Saci, Sahanlik) ve
    /// PolyBeam (U Bukumlu Sac) elemanlarini Tekla'ya aktarir.
    /// - Duz birlesimde (Butt) gercek Solid olcumu ile ic aciklik kirpmasi; 45° gonyede (Miter45) tam boy + Fitting kesimi.
    /// - Sahanlik cevre cercevesi ve ic kayitlarini (Dikey Y / Yatay X) ayni dis-sinir + Solid kurallariyla olusturur.
    /// - Her basamagi ve sahanligi kendi icinde Sub-Assembly olarak kaynaklayip sase ana montajina baglar.
    /// </summary>
    public static class TeklaModelBuilder
    {
        private class FrameSolidInfo
        {
            public double InnerFrontAlongDir;
            public double InnerBackAlongDir;
            public double InnerMinY;
            public double InnerMaxY;
            public bool HasSideYBounds;
            public double BottomZ;
            public double TopZ;
            public Vector3 FlightDir;
        }

        /// <summary>Son calistirmada eklenemeyen parcalarin profil/malzeme listesi.</summary>
        public static string FailedProfiles { get { return string.Join(", ", new List<string>(_failed).ToArray()); } }
        private static readonly HashSet<string> _failed = new HashSet<string>();
        private static int _boltsFailed, _cutsFailed, _weldsFailed;
        private static readonly HashSet<string> _otherStandards = new HashSet<string>();

        /// <summary>Son calistirmada modele islenemeyenler; sessiz kalirsa eksik delik/kesim ancak imalatta fark edilir.</summary>
        public static List<string> TakeIssues(int inserted, int total)
        {
            var list = new List<string>();
            if (inserted < total) list.Add((total - inserted) + " parça oluşturulamadı; profil/malzeme kataloğunu kontrol edin: " + FailedProfiles);
            if (_cutsFailed > 0) list.Add(_cutsFailed + " uç kesimi uygulanamadı; bu parçaların boyunu ve uç açısını modelde kontrol edin.");
            if (_boltsFailed > 0) list.Add(_boltsFailed + " cıvata/delik grubu oluşturulamadı; cıvata kataloğunu kontrol edin.");
            if (_otherStandards.Count > 0) list.Add("İstenen cıvata standardı katalogda yok; şununla kuruldu: " + string.Join(", ", new List<string>(_otherStandards).ToArray()));
            if (_weldsFailed > 0) list.Add(_weldsFailed + " kaynak oluşturulamadı; montajları modelde kontrol edin.");
            return list;
        }

        private static T Track<T>(T part, bool ok) where T : Part
        {
            if (ok) return part;
            _failed.Add(part.Profile.ProfileString + " (" + part.Material.MaterialString + ")");
            return null;
        }

        public static int Create(Model model, StairGeometryResult result, out int total, out int weldsCreated, out int directAsms, out int topAsms, out string diag)
        {
            directAsms = 0;
            topAsms = 0;
            diag = "";
            _partToGroup = new Dictionary<int, string>();
            _allParts = new List<Part>();
            _failed.Clear();
            _otherStandards.Clear();
            _boltsFailed = _cutsFailed = _weldsFailed = 0;
            total = result.Beams.Count + result.Plates.Count + result.PolyBeams.Count;
            int inserted = 0;
            weldsCreated = 0;

            var groupMain = new Dictionary<string, ModelObject>();
            var groupSecondaries = new Dictionary<string, List<ModelObject>>();
            var subAssemblyLinks = new List<KeyValuePair<string, string>>();
            var siteWeldLinks = new List<KeyValuePair<string, string>>();
            var frameInfo = new Dictionary<int, FrameSolidInfo>();
            var taggedParts = new Dictionary<string, Part>(StringComparer.OrdinalIgnoreCase);

            var pass1 = new List<BeamSpec>();   // TreadFront, TreadBack, LandingFront, LandingBack
            var pass2A = new List<BeamSpec>();  // TreadLeft, TreadRight, LandingLeft, LandingRight
            var pass2B = new List<BeamSpec>();  // TreadStiffener, LandingStiffener
            var pass3 = new List<BeamSpec>();   // Stringer
            var pass4 = new List<BeamSpec>();   // Pedestal & Generic (Winder frame/stiffeners)

            foreach (BeamSpec s in result.Beams)
            {
                if (s.Role == BeamRole.TreadFront || s.Role == BeamRole.TreadBack ||
                    s.Role == BeamRole.LandingFront || s.Role == BeamRole.LandingBack)
                    pass1.Add(s);
                else if (s.Role == BeamRole.TreadLeft || s.Role == BeamRole.TreadRight ||
                         s.Role == BeamRole.LandingLeft || s.Role == BeamRole.LandingRight)
                    pass2A.Add(s);
                else if (s.Role == BeamRole.TreadStiffener || s.Role == BeamRole.LandingStiffener)
                    pass2B.Add(s);
                else if (s.Role == BeamRole.Stringer)
                    pass3.Add(s);
                else
                    pass4.Add(s);
            }

            // PASS 1: On & Arka basamak ve sahanlik cerceveleri
            var frontBeams = new Dictionary<int, Beam>();
            var backBeams = new Dictionary<int, Beam>();
            var frontDirs = new Dictionary<int, Vector3>();
            var frontTopZ = new Dictionary<int, double>();
            foreach (BeamSpec spec in pass1)
            {
                Beam b = InsertBeam(spec, spec.Start, spec.End);
                if (b == null) continue;
                inserted++;
                if (!string.IsNullOrEmpty(spec.PartTag))
                    taggedParts[spec.PartTag] = b;
                ApplyFitting(b, spec.StartFitting);
                ApplyFitting(b, spec.EndFitting);
                RecordGroup(spec.AssemblyGroup, spec.IsGroupMainPart, spec.ParentAssemblyGroup, spec.ConnectAsSubAssembly, spec.ConnectAsSiteWeld, b, groupMain, groupSecondaries, subAssemblyLinks, siteWeldLinks);
                if (spec.Role == BeamRole.TreadFront || spec.Role == BeamRole.LandingFront)
                {
                    frontBeams[spec.TreadIndex] = b;
                    frontDirs[spec.TreadIndex] = spec.FlightDir;
                    frontTopZ[spec.TreadIndex] = spec.Start.Z;
                }
                else
                {
                    backBeams[spec.TreadIndex] = b;
                }
            }

            double actualFrameDepth = -1.0;
            foreach (var kv in frontBeams)
            {
                int idx = kv.Key;
                Beam fb = kv.Value;
                Beam bb;
                backBeams.TryGetValue(idx, out bb);
                Vector3 dir = frontDirs[idx];
                double topZ = frontTopZ[idx];
                try
                {
                    Solid sf = fb.GetSolid();
                    Solid sb = bb != null ? bb.GetSolid() : null;
                    double botZ = sf != null ? sf.MinimumPoint.Z : topZ - 50.0;
                    if (sb != null && sb.MinimumPoint.Z < botZ) botZ = sb.MinimumPoint.Z;

                    double innerFront = sf != null ? ProjectSolidMax(sf, dir) : DotXY(fb.StartPoint, dir);
                    double innerBack = sb != null ? ProjectSolidMin(sb, dir) : (bb != null ? DotXY(bb.StartPoint, dir) : innerFront + result.ActualGoing);

                    frameInfo[idx] = new FrameSolidInfo
                    {
                        TopZ = topZ,
                        BottomZ = botZ,
                        InnerFrontAlongDir = innerFront,
                        InnerBackAlongDir = innerBack,
                        FlightDir = dir
                    };
                    if (idx >= 0 && actualFrameDepth < 0 && topZ - botZ > 1.0)
                        actualFrameDepth = topZ - botZ;
                }
                catch { }
            }

            // PASS 2A: Sol/Sag yan cerceveler (Butt ise ic yuzlere kirp; Miter45 ise tam boy + 45° Fitting)
            var landRightBeams = new Dictionary<int, Beam>();
            var landLeftBeams = new Dictionary<int, Beam>();
            foreach (BeamSpec spec in pass2A)
            {
                Point3 st = spec.Start;
                Point3 en = spec.End;
                FrameSolidInfo info;
                if (!spec.IsMitered && frameInfo.TryGetValue(spec.TreadIndex, out info) && info.InnerBackAlongDir - info.InnerFrontAlongDir > 5.0)
                {
                    double curSt = st.X * info.FlightDir.X + st.Y * info.FlightDir.Y;
                    double curEn = en.X * info.FlightDir.X + en.Y * info.FlightDir.Y;
                    double dSt = info.InnerFrontAlongDir - curSt;
                    double dEn = info.InnerBackAlongDir - curEn;
                    st = new Point3(st.X + info.FlightDir.X * dSt, st.Y + info.FlightDir.Y * dSt, st.Z);
                    en = new Point3(en.X + info.FlightDir.X * dEn, en.Y + info.FlightDir.Y * dEn, en.Z);
                }
                Beam b = InsertBeam(spec, st, en);
                if (b == null) continue;
                inserted++;
                if (!string.IsNullOrEmpty(spec.PartTag))
                    taggedParts[spec.PartTag] = b;
                ApplyFitting(b, spec.StartFitting);
                ApplyFitting(b, spec.EndFitting);
                RecordGroup(spec.AssemblyGroup, spec.IsGroupMainPart, spec.ParentAssemblyGroup, spec.ConnectAsSubAssembly, spec.ConnectAsSiteWeld, b, groupMain, groupSecondaries, subAssemblyLinks, siteWeldLinks);

                if (spec.Role == BeamRole.LandingRight) landRightBeams[spec.TreadIndex] = b;
                else if (spec.Role == BeamRole.LandingLeft) landLeftBeams[spec.TreadIndex] = b;
            }

            // Sahanlik Y-yonu ic sinirlarini olc (Dikey Y sahanlik kayitlari icin)
            foreach (var kv in landRightBeams)
            {
                FrameSolidInfo info;
                Beam lb;
                if (!frameInfo.TryGetValue(kv.Key, out info) || !landLeftBeams.TryGetValue(kv.Key, out lb)) continue;
                try
                {
                    Solid sr = kv.Value.GetSolid();
                    Solid sl = lb.GetSolid();
                    if (sr != null && sl != null && sl.MinimumPoint.Y - sr.MaximumPoint.Y > 5.0)
                    {
                        info.InnerMinY = sr.MaximumPoint.Y;
                        info.InnerMaxY = sl.MinimumPoint.Y;
                        info.HasSideYBounds = true;
                    }
                }
                catch { }
            }

            // PASS 2B: Basamak & Sahanlik ic ara kayitlari (gercek ic yuzler arasi)
            foreach (BeamSpec spec in pass2B)
            {
                Point3 st = spec.Start;
                Point3 en = spec.End;
                FrameSolidInfo info;
                if (frameInfo.TryGetValue(spec.TreadIndex, out info))
                {
                    if (spec.Role == BeamRole.LandingStiffener && Math.Abs(spec.FlightDir.Y) > 0.5)
                    {
                        if (info.HasSideYBounds)
                        {
                            st = new Point3(st.X, info.InnerMinY, st.Z);
                            en = new Point3(en.X, info.InnerMaxY, en.Z);
                        }
                    }
                    else if (info.InnerBackAlongDir - info.InnerFrontAlongDir > 5.0)
                    {
                        double curSt = st.X * info.FlightDir.X + st.Y * info.FlightDir.Y;
                        double curEn = en.X * info.FlightDir.X + en.Y * info.FlightDir.Y;
                        double dSt = info.InnerFrontAlongDir - curSt;
                        double dEn = info.InnerBackAlongDir - curEn;
                        st = new Point3(st.X + info.FlightDir.X * dSt, st.Y + info.FlightDir.Y * dSt, st.Z);
                        en = new Point3(en.X + info.FlightDir.X * dEn, en.Y + info.FlightDir.Y * dEn, en.Z);
                    }
                }
                Beam b = InsertBeam(spec, st, en);
                if (b == null) continue;
                inserted++;
                if (!string.IsNullOrEmpty(spec.PartTag))
                    taggedParts[spec.PartTag] = b;
                ApplyFitting(b, spec.StartFitting);
                ApplyFitting(b, spec.EndFitting);
                RecordGroup(spec.AssemblyGroup, spec.IsGroupMainPart, spec.ParentAssemblyGroup, spec.ConnectAsSubAssembly, spec.ConnectAsSiteWeld, b, groupMain, groupSecondaries, subAssemblyLinks, siteWeldLinks);
            }

            // PASS 2C: U Bukumlu Sac Basamaklar (PolyBeam - v19..2026 uyumlu)
            foreach (PolyBeamSpec pbSpec in result.PolyBeams)
            {
                PolyBeam pb = InsertPolyBeam(pbSpec);
                if (pb == null) continue;
                inserted++;
                if (actualFrameDepth < 0 && pbSpec.AssemblyGroup != null && pbSpec.AssemblyGroup.StartsWith("TREAD_"))
                {
                    try
                    {
                        Solid sp = pb.GetSolid();
                        if (sp != null && sp.MaximumPoint.Z - sp.MinimumPoint.Z > 1.0)
                            actualFrameDepth = sp.MaximumPoint.Z - sp.MinimumPoint.Z;
                    }
                    catch { }
                }
                RecordGroup(pbSpec.AssemblyGroup, pbSpec.IsGroupMainPart, pbSpec.ParentAssemblyGroup, pbSpec.ConnectAsSubAssembly, pbSpec.ConnectAsSiteWeld, pb, groupMain, groupSecondaries, subAssemblyLinks, siteWeldLinks);
            }

            // PASS 2D: ContourPlate elemanlari (Sac Sasi, Bayrak/Oturma Saci, Basamak/Sahanlik Ust Saci, Taban/Alin Plakalari)
            foreach (ContourPlateSpec plSpec in result.Plates)
            {
                ContourPlate cp = InsertContourPlate(plSpec);
                if (cp == null) continue;
                inserted++;
                if (!string.IsNullOrEmpty(plSpec.PartTag))
                    taggedParts[plSpec.PartTag] = cp;
                RecordGroup(plSpec.AssemblyGroup, plSpec.IsGroupMainPart, plSpec.ParentAssemblyGroup, plSpec.ConnectAsSubAssembly, plSpec.ConnectAsSiteWeld, cp, groupMain, groupSecondaries, subAssemblyLinks, siteWeldLinks);
            }

            // PASS 3: Egimli Sasi kirisleri (Monocoque / Dualcoque) + gercek basamak altina Z uyarlama + alt/ust Fitting
            double zShift = 0.0;
            if (actualFrameDepth > 1.0 && pass3.Count > 0 && frameInfo.Count > 0)
            {
                foreach (var kv in frameInfo)
                {
                    if (kv.Key < 0) continue; // Sahanliklari atla, sadece basamak
                    double expectedSpecFh = 0;
                    foreach (var p4 in pass4)
                    {
                        if (p4.Role == BeamRole.Pedestal && p4.TreadIndex == kv.Key && p4.EndFitting != null)
                        {
                            expectedSpecFh = (kv.Value.TopZ - p4.EndFitting.Origin.Z) - result.SupportZGap;
                            break;
                        }
                    }
                    if (expectedSpecFh > 1.0)
                    {
                        zShift = expectedSpecFh - actualFrameDepth;
                        break;
                    }
                }
            }

            foreach (BeamSpec spec in pass3)
            {
                Point3 st = new Point3(spec.Start.X, spec.Start.Y, spec.Start.Z + zShift);
                Point3 en = new Point3(spec.End.X, spec.End.Y, spec.End.Z + zShift);
                PlaneSpec sFit = spec.StartFitting;
                PlaneSpec eFit = spec.EndFitting;
                if (Math.Abs(zShift) > 0.1)
                {
                    if (sFit != null && sFit.Origin.Z > 0.1)
                        sFit = new PlaneSpec { Origin = new Point3(sFit.Origin.X, sFit.Origin.Y, sFit.Origin.Z + zShift), AxisX = sFit.AxisX, AxisY = sFit.AxisY };
                    if (eFit != null && eFit.Origin.Z > 0.1)
                        eFit = new PlaneSpec { Origin = new Point3(eFit.Origin.X, eFit.Origin.Y, eFit.Origin.Z + zShift), AxisX = eFit.AxisX, AxisY = eFit.AxisY };
                }
                Beam b = InsertBeam(spec, st, en);
                if (b == null) continue;
                inserted++;
                if (!string.IsNullOrEmpty(spec.PartTag))
                    taggedParts[spec.PartTag] = b;
                ApplyFitting(b, sFit);
                ApplyFitting(b, eFit);
                ApplyCut(b, spec.StartCutPlane);
                ApplyCut(b, spec.EndCutPlane);
                RecordGroup(spec.AssemblyGroup, spec.IsGroupMainPart, spec.ParentAssemblyGroup, spec.ConnectAsSubAssembly, spec.ConnectAsSiteWeld, b, groupMain, groupSecondaries, subAssemblyLinks, siteWeldLinks);
            }

            // PASS 4: Basamak Ayaklari (cift Fitting) + Doner basamak poligon cerceve/kirpilmis kayitlar
            foreach (BeamSpec spec in pass4)
            {
                Point3 st = spec.Start;
                Point3 en = spec.End;
                PlaneSpec botFit = spec.StartFitting;
                PlaneSpec topFit = spec.EndFitting;

                if (spec.Role == BeamRole.Pedestal && Math.Abs(zShift) > 0.1)
                {
                    st = new Point3(st.X, st.Y, st.Z + zShift);
                    en = new Point3(en.X, en.Y, en.Z + zShift);
                    if (botFit != null && botFit.Origin.Z > 0.1)
                        botFit = new PlaneSpec { Origin = new Point3(botFit.Origin.X, botFit.Origin.Y, Math.Max(0.0, botFit.Origin.Z + zShift)), AxisX = botFit.AxisX, AxisY = botFit.AxisY };
                    if (topFit != null)
                        topFit = new PlaneSpec { Origin = new Point3(topFit.Origin.X, topFit.Origin.Y, topFit.Origin.Z + zShift), AxisX = topFit.AxisX, AxisY = topFit.AxisY };
                }

                Beam b = InsertBeam(spec, st, en);
                if (b == null) continue;
                inserted++;
                if (!string.IsNullOrEmpty(spec.PartTag))
                    taggedParts[spec.PartTag] = b;
                ApplyFitting(b, botFit);
                ApplyFitting(b, topFit);
                ApplyCut(b, spec.StartCutPlane);
                ApplyCut(b, spec.EndCutPlane);
                RecordGroup(spec.AssemblyGroup, spec.IsGroupMainPart, spec.ParentAssemblyGroup, spec.ConnectAsSubAssembly, spec.ConnectAsSiteWeld, b, groupMain, groupSecondaries, subAssemblyLinks, siteWeldLinks);
            }

            // PASS 4B: Civata ve Delikler (BoltXYList - v19..2026 tam uyumlu, 1-tabanli delik iptali destekli)
            if (result.Bolts != null)
            {
                foreach (BoltSpec bs in result.Bolts)
                {
                    if (bs == null || bs.DistX == null || bs.DistX.Count == 0 || string.IsNullOrEmpty(bs.PrimaryPartTag)) continue;
                    Part primary;
                    if (!taggedParts.TryGetValue(bs.PrimaryPartTag, out primary) || primary == null) continue;
                    Part secondary = primary;
                    if (!string.IsNullOrEmpty(bs.SecondaryPartTag))
                    {
                        Part secFound;
                        if (taggedParts.TryGetValue(bs.SecondaryPartTag, out secFound) && secFound != null)
                            secondary = secFound;
                    }
                    if (!InsertBoltGroup(bs, primary, secondary)) _boltsFailed++;
                }
            }

            // PASS 4C: Onceki calistirmadan kalan kirli assembly / gruplar-arasi kaynaklari temizle
            int delW, dirtyA, expA;
            SanitizeStaleAssemblies(out delW, out dirtyA, out expA);
            diag = "delW=" + delW + ",dirtyA=" + dirtyA + ",expA=" + expA;

            // PASS 5: Grup ici atolye kaynaklari (basamaklar & sahanliklar kendi icinde Sub-Assembly, ayaklar/bayrak saclari saseye)
            foreach (var kv in groupSecondaries)
            {
                ModelObject main;
                if (!groupMain.TryGetValue(kv.Key, out main) || main == null) continue;
                foreach (ModelObject sec in kv.Value)
                {
                    if (CreateShopWeld(main, sec, connectAssemblies: false))
                        weldsCreated++;
                    else _weldsFailed++;
                }
            }

            // PASS 5B: Her grubun KENDI ayri Assembly'si oldugunu garanti et (basamak/sahanlik/kolon/sase)
            EnforceDistinctGroupAssemblies(groupMain, groupSecondaries);

            // PASS 6: Basamak ve sahanlik alt-montajlarini sase ana montajina ConnectAssemblies=true ile kaynakla
            foreach (var link in subAssemblyLinks)
            {
                ModelObject childMain, parentMain;
                if (groupMain.TryGetValue(link.Key, out childMain) &&
                    groupMain.TryGetValue(link.Value, out parentMain) &&
                    childMain != null && parentMain != null)
                {
                    if (CreateShopWeld(parentMain, childMain, connectAssemblies: true))
                        weldsCreated++;
                    else _weldsFailed++;
                }
            }

            // PASS 6B: Bagimsiz montajlar ile sase arasina opsiyonel Santiye Kaynagi (ShopWeld=false -> Assembly'leri birlestirmez)
            foreach (var link in siteWeldLinks)
            {
                ModelObject childMain, parentMain;
                if (groupMain.TryGetValue(link.Key, out childMain) &&
                    groupMain.TryGetValue(link.Value, out parentMain) &&
                    childMain != null && parentMain != null)
                {
                    if (CreateSiteWeld(parentMain, childMain))
                        weldsCreated++;
                    else _weldsFailed++;
                }
            }

            CountAssemblies(groupMain, out directAsms, out topAsms);
            return inserted;
        }

        // ---------- Assembly hijyeni: Modify sonrasi kirli/eski Assembly kaliplarini temizler ----------
        private static Dictionary<int, string> _partToGroup = new Dictionary<int, string>();
        private static List<Part> _allParts = new List<Part>();

        private static void SanitizeStaleAssemblies(out int delW, out int dirtyA, out int expA)
        {
            delW = 0; dirtyA = 0; expA = 0;

            // 1) Tum dogrudan assembly'leri, ust montajlari ve kirli (>1 grup iceren) assembly'leri tespit et
            var direct = new List<TAssembly>();
            var seenAsm = new HashSet<int>();
            foreach (Part pt in _allParts)
            {
                try
                {
                    TAssembly a = pt.GetAssembly();
                    if (a != null && seenAsm.Add(a.Identifier.ID)) direct.Add(a);
                }
                catch { }
            }
            var parents = new List<TAssembly>();
            var seenParent = new HashSet<int>();
            var dirtyAsms = new List<TAssembly>();
            var dirtyPartIds = new HashSet<int>();
            foreach (TAssembly a in direct)
            {
                try
                {
                    TAssembly pa = a.GetAssembly();
                    if (pa != null && seenParent.Add(pa.Identifier.ID)) parents.Add(pa);

                    Part mp = a.GetMainPart() as Part;
                    if (mp == null) continue;
                    string mainGrp;
                    if (!_partToGroup.TryGetValue(mp.Identifier.ID, out mainGrp)) continue;

                    bool isDirty = (a.GetSubAssemblies().Count > 0);
                    var memberIds = new List<int>();
                    memberIds.Add(mp.Identifier.ID);
                    foreach (object o in a.GetSecondaries())
                    {
                        Part sp = o as Part;
                        if (sp == null) continue;
                        memberIds.Add(sp.Identifier.ID);
                        string g;
                        if (_partToGroup.TryGetValue(sp.Identifier.ID, out g) && !string.Equals(g, mainGrp, StringComparison.Ordinal))
                            isDirty = true;
                    }
                    if (isDirty)
                    {
                        dirtyAsms.Add(a);
                        foreach (int id in memberIds) dirtyPartIds.Add(id);
                    }
                }
                catch { }
            }
            dirtyA = dirtyAsms.Count;

            // 2) Gruplar-arasi VEYA kirli assembly icindeki bilesen kaynaklarini sil (kullanici elle kaynaklarina dokunma)
            var seenWelds = new HashSet<int>();
            var toDelete = new List<BaseWeld>();
            foreach (Part pt in _allParts)
            {
                try
                {
                    ModelObjectEnumerator we = pt.GetWelds();
                    while (we.MoveNext())
                    {
                        BaseWeld w = we.Current as BaseWeld;
                        if (w == null || !seenWelds.Add(w.Identifier.ID)) continue;
                        Part mo = w.MainObject as Part;
                        Part so = w.SecondaryObject as Part;
                        if (mo == null || so == null) continue;
                        string g1, g2;
                        if (!_partToGroup.TryGetValue(mo.Identifier.ID, out g1) || !_partToGroup.TryGetValue(so.Identifier.ID, out g2)) continue;
                        if (w.GetFatherComponent() == null) continue;
                        bool crossGroup = !string.Equals(g1, g2, StringComparison.Ordinal);
                        bool inDirty = dirtyPartIds.Contains(mo.Identifier.ID) || dirtyPartIds.Contains(so.Identifier.ID);
                        if (crossGroup || inDirty)
                            toDelete.Add(w);
                    }
                }
                catch { }
            }
            foreach (BaseWeld w in toDelete)
            {
                try { if (w.Delete()) delW++; } catch { }
            }

            // 3) Eski ust montajlardaki (sase) alt-montaj baglarini temizle
            foreach (TAssembly pa in parents)
            {
                try
                {
                    Part pmp = pa.GetMainPart() as Part;
                    if (pmp == null || !_partToGroup.ContainsKey(pmp.Identifier.ID)) continue;
                    var subs = new List<ModelObject>();
                    foreach (object so in pa.GetSubAssemblies())
                    {
                        ModelObject sub = so as ModelObject;
                        if (sub != null) subs.Add(sub);
                    }
                    foreach (ModelObject sub in subs) { try { pa.Remove(sub); } catch { } }
                    pa.Modify();
                    if (pa.GetSubAssemblies().Count > 0) pa.Delete();
                }
                catch { }
            }

            // 4) Artik kaynaksiz olan kirli assembly'lerin tum parcalarini ayir ve patlat (parcalar silinmez)
            foreach (TAssembly a in dirtyAsms)
            {
                try
                {
                    var secs = new List<ModelObject>();
                    foreach (object o in a.GetSecondaries())
                    {
                        ModelObject s = o as ModelObject;
                        if (s != null) secs.Add(s);
                    }
                    foreach (ModelObject s in secs) { try { a.Remove(s); } catch { } }
                    a.Modify();
                    if (a.Delete()) expA++;
                }
                catch { }
            }
        }

        private static void DeleteComponentWeldsForGroup(string group, Dictionary<string, ModelObject> groupMain, Dictionary<string, List<ModelObject>> groupSecondaries)
        {
            var pts = new List<Part>();
            ModelObject mo;
            if (groupMain.TryGetValue(group, out mo) && mo is Part) pts.Add((Part)mo);
            List<ModelObject> secs;
            if (groupSecondaries.TryGetValue(group, out secs))
            {
                foreach (ModelObject s in secs) if (s is Part) pts.Add((Part)s);
            }
            var seen = new HashSet<int>();
            foreach (Part pt in pts)
            {
                try
                {
                    ModelObjectEnumerator we = pt.GetWelds();
                    while (we.MoveNext())
                    {
                        BaseWeld w = we.Current as BaseWeld;
                        if (w == null || !seen.Add(w.Identifier.ID)) continue;
                        if (w.GetFatherComponent() != null)
                        {
                            try { w.Delete(); } catch { }
                        }
                    }
                }
                catch { }
            }
        }

        private static void EnforceDistinctGroupAssemblies(Dictionary<string, ModelObject> groupMain, Dictionary<string, List<ModelObject>> groupSecondaries)
        {
            for (int round = 0; round < 2; round++)
            {
                var byAsm = new Dictionary<int, List<string>>();
                var asmObj = new Dictionary<int, TAssembly>();
                foreach (KeyValuePair<string, ModelObject> kv in groupMain)
                {
                    try
                    {
                        Part mp = kv.Value as Part;
                        if (mp == null) continue;
                        TAssembly a = mp.GetAssembly();
                        if (a == null) continue;
                        int id = a.Identifier.ID;
                        List<string> lst;
                        if (!byAsm.TryGetValue(id, out lst)) { lst = new List<string>(); byAsm[id] = lst; asmObj[id] = a; }
                        lst.Add(kv.Key);
                    }
                    catch { }
                }
                var affected = new List<string>();
                foreach (KeyValuePair<int, List<string>> kv in byAsm)
                {
                    if (kv.Value.Count == 1)
                    {
                        try
                        {
                            Part mp = groupMain[kv.Value[0]] as Part;
                            TAssembly a = asmObj[kv.Key];
                            Part cur = a.GetMainPart() as Part;
                            if (mp != null && (cur == null || cur.Identifier.ID != mp.Identifier.ID))
                            {
                                a.SetMainPart(mp);
                                a.Modify();
                            }
                        }
                        catch { }
                        continue;
                    }
                    foreach (string g in kv.Value)
                        DeleteComponentWeldsForGroup(g, groupMain, groupSecondaries);
                    try
                    {
                        TAssembly shared = asmObj[kv.Key];
                        var secs = new List<ModelObject>();
                        foreach (object o in shared.GetSecondaries()) { ModelObject s = o as ModelObject; if (s != null) secs.Add(s); }
                        foreach (ModelObject s in secs) { try { shared.Remove(s); } catch { } }
                        shared.Modify();
                        shared.Delete();
                    }
                    catch { }
                    affected.AddRange(kv.Value);
                }
                if (affected.Count == 0) break;
                foreach (string g in affected)
                {
                    ModelObject main;
                    List<ModelObject> secs;
                    if (!groupMain.TryGetValue(g, out main) || main == null) continue;
                    if (!groupSecondaries.TryGetValue(g, out secs)) continue;
                    foreach (ModelObject sec in secs)
                    {
                        try { CreateShopWeld(main, sec, connectAssemblies: false); } catch { }
                    }
                }
            }
        }

        private static void CountAssemblies(Dictionary<string, ModelObject> groupMain, out int directAsms, out int topAsms)
        {
            var d = new HashSet<int>();
            var t = new HashSet<int>();
            foreach (KeyValuePair<string, ModelObject> kv in groupMain)
            {
                try
                {
                    Part mp = kv.Value as Part;
                    if (mp == null) continue;
                    TAssembly a = mp.GetAssembly();
                    if (a == null) continue;
                    d.Add(a.Identifier.ID);
                    TAssembly top = a;
                    int guard = 0;
                    while (top.GetAssembly() != null && guard++ < 10) top = top.GetAssembly();
                    t.Add(top.Identifier.ID);
                }
                catch { }
            }
            directAsms = d.Count;
            topAsms = t.Count;
        }

        private static double DotXY(TPoint pt, Vector3 dir) { return pt.X * dir.X + pt.Y * dir.Y; }

        private static double ProjectSolidMax(Solid s, Vector3 dir)
        {
            double x = dir.X >= 0 ? s.MaximumPoint.X : s.MinimumPoint.X;
            double y = dir.Y >= 0 ? s.MaximumPoint.Y : s.MinimumPoint.Y;
            return x * dir.X + y * dir.Y;
        }

        private static double ProjectSolidMin(Solid s, Vector3 dir)
        {
            double x = dir.X >= 0 ? s.MinimumPoint.X : s.MaximumPoint.X;
            double y = dir.Y >= 0 ? s.MinimumPoint.Y : s.MaximumPoint.Y;
            return x * dir.X + y * dir.Y;
        }

        private static Beam InsertBeam(BeamSpec spec, Point3 start, Point3 end)
        {
            if (start.DistanceTo(end) < 1.0) return null;
            var beam = new Beam(new TPoint(start.X, start.Y, start.Z),
                                new TPoint(end.X, end.Y, end.Z));
            beam.Profile.ProfileString = spec.Profile;
            beam.Material.MaterialString = spec.Material;
            beam.Name = spec.Name;
            beam.Class = spec.Class;
            beam.PartNumber.Prefix = spec.PartPrefix;
            beam.PartNumber.StartNumber = spec.PartStartNumber > 0 ? spec.PartStartNumber : 1;
            beam.AssemblyNumber.Prefix = string.IsNullOrEmpty(spec.AssemblyPrefix) ? spec.PartPrefix : spec.AssemblyPrefix;
            beam.AssemblyNumber.StartNumber = spec.AssemblyStartNumber > 0 ? spec.AssemblyStartNumber : 1;
            beam.Position.Plane = MapPlane(spec.PlanePosition);
            beam.Position.Depth = MapDepth(spec.DepthPosition);
            beam.Position.Rotation = MapRotation(spec.Rotation);
            beam.Position.RotationOffset = spec.RotationOffset;
            bool ok = beam.Insert();
            if (ok && spec.CheckExtent > 0.0) AlignSection(beam, spec);
            return Track(beam, ok);
        }

        /// <summary>
        /// Lama/dikdortgen kesitte genis yuzun dogru yone baktigini gercek katidan olcer; ters ise parcayi ekseni etrafinda 90 derece dondurur.
        /// </summary>
        private static void AlignSection(Beam beam, BeamSpec spec)
        {
            double h, w;
            ProfileDimensionParser.Parse(spec.Profile, out h, out w);
            bool skew = Math.Abs(beam.Position.RotationOffset) > 0.01;
            if (!skew && Math.Abs(h - w) < 1.0) return;
            Position.RotationEnum first = beam.Position.Rotation;
            double off = beam.Position.RotationOffset;
            try
            {
                double other = Math.Abs(spec.CheckExtent - h) < Math.Abs(spec.CheckExtent - w) ? w : h;
                Position.RotationEnum turned = (first == Position.RotationEnum.TOP || first == Position.RotationEnum.BELOW)
                    ? Position.RotationEnum.FRONT : Position.RotationEnum.TOP;
                // Egik dogrultuda ofsetin isareti kesit yonune gore degisir; dogru olan olcumle bulunur
                Position.RotationEnum[] rot = skew ? new[] { first, first, turned, turned } : new[] { first, turned };
                double[] offs = skew ? new[] { off, -off, off, -off } : new[] { 0.0, 0.0 };
                for (int i = 0; i < rot.Length; i++)
                {
                    if (i > 0)
                    {
                        beam.Position.Rotation = rot[i];
                        beam.Position.RotationOffset = offs[i];
                        beam.Modify();
                    }
                    if (Math.Abs(Extent(beam, spec.CheckDir) - spec.CheckExtent) >= 1.0) continue;
                    // Ince lama yanlis acida da ayni genisligi verebilir; dik yon de tutmali
                    if (skew && Math.Abs(Extent(beam, Vector3.Cross(spec.End - spec.Start, spec.CheckDir).Normalized()) - other) >= 1.0) continue;
                    return;
                }
                beam.Position.Rotation = first;
                beam.Position.RotationOffset = off;
                beam.Modify();
            }
            catch (Exception) { /* kati okunamazsa parca oldugu gibi kalir */ }
        }

        /// <summary>Katinin verilen dogrultudaki boyu; eksene paralelse sinir kutusundan, degilse koselerinden.</summary>
        private static double Extent(Beam beam, Vector3 dir)
        {
            Solid s = beam.GetSolid();
            if (Math.Abs(dir.Z) < 1e-6 && Math.Abs(dir.X) > 0.99999) return s.MaximumPoint.X - s.MinimumPoint.X;
            if (Math.Abs(dir.Z) < 1e-6 && Math.Abs(dir.Y) > 0.99999) return s.MaximumPoint.Y - s.MinimumPoint.Y;
            double min = double.MaxValue, max = double.MinValue;
            var faces = s.GetFaceEnumerator();
            while (faces.MoveNext())
            {
                var loops = ((Tekla.Structures.Solid.Face)faces.Current).GetLoopEnumerator();
                while (loops.MoveNext())
                {
                    var pts = ((Tekla.Structures.Solid.Loop)loops.Current).GetVertexEnumerator();
                    while (pts.MoveNext())
                    {
                        TPoint q = (TPoint)pts.Current;
                        double d = q.X * dir.X + q.Y * dir.Y + q.Z * dir.Z;
                        if (d < min) min = d;
                        if (d > max) max = d;
                    }
                }
            }
            return max - min;
        }

        private static ContourPlate InsertContourPlate(ContourPlateSpec spec)
        {
            bool hasDetailed = spec.DetailedPoints != null && spec.DetailedPoints.Count >= 3;
            if (!hasDetailed && (spec.Points == null || spec.Points.Count < 3)) return null;

            var cp = new ContourPlate();
            cp.Profile.ProfileString = "PL" + spec.Thickness.ToString("0.##", CultureInfo.InvariantCulture);
            cp.Material.MaterialString = spec.Material;
            cp.Name = spec.Name;
            cp.Class = spec.Class;
            cp.PartNumber.Prefix = string.IsNullOrEmpty(spec.PartPrefix) ? "PL" : spec.PartPrefix;
            cp.PartNumber.StartNumber = spec.PartStartNumber > 0 ? spec.PartStartNumber : 1;
            cp.AssemblyNumber.Prefix = string.IsNullOrEmpty(spec.AssemblyPrefix) ? cp.PartNumber.Prefix : spec.AssemblyPrefix;
            cp.AssemblyNumber.StartNumber = spec.AssemblyStartNumber > 0 ? spec.AssemblyStartNumber : 1;
            cp.Position.Depth = MapDepth(spec.DepthPosition);

            if (hasDetailed)
            {
                var cleanD = new List<ContourPointSpec>();
                foreach (ContourPointSpec dp in spec.DetailedPoints)
                {
                    if (cleanD.Count == 0 || cleanD[cleanD.Count - 1].Point.DistanceTo(dp.Point) >= 0.5)
                        cleanD.Add(dp);
                }
                if (cleanD.Count > 1 && cleanD[cleanD.Count - 1].Point.DistanceTo(cleanD[0].Point) < 0.5)
                    cleanD.RemoveAt(cleanD.Count - 1);
                if (cleanD.Count < 3) return null;

                foreach (ContourPointSpec dp in cleanD)
                {
                    Chamfer ch = dp.LineChamferSize > 0.1
                        ? new Chamfer(dp.LineChamferSize, dp.LineChamferSize, Chamfer.ChamferTypeEnum.CHAMFER_LINE)
                        : null;
                    cp.AddContourPoint(new ContourPoint(new TPoint(dp.Point.X, dp.Point.Y, dp.Point.Z), ch));
                }
            }
            else
            {
                var cleanP = new List<Point3>();
                foreach (Point3 pt in spec.Points)
                {
                    if (cleanP.Count == 0 || cleanP[cleanP.Count - 1].DistanceTo(pt) >= 0.5)
                        cleanP.Add(pt);
                }
                if (cleanP.Count > 1 && cleanP[cleanP.Count - 1].DistanceTo(cleanP[0]) < 0.5)
                    cleanP.RemoveAt(cleanP.Count - 1);
                if (cleanP.Count < 3) return null;

                foreach (Point3 pt in cleanP)
                    cp.AddContourPoint(new ContourPoint(new TPoint(pt.X, pt.Y, pt.Z), null));
            }
            return Track(cp, cp.Insert());
        }

        private static PolyBeam InsertPolyBeam(PolyBeamSpec spec)
        {
            if (spec.Points == null || spec.Points.Count < 2) return null;
            var cleanPts = new List<PolyBeamPointSpec>();
            foreach (PolyBeamPointSpec pt in spec.Points)
            {
                if (cleanPts.Count == 0 || cleanPts[cleanPts.Count - 1].Point.DistanceTo(pt.Point) >= 0.5)
                    cleanPts.Add(pt);
            }
            if (cleanPts.Count < 2) return null;

            var pb = new PolyBeam();
            pb.Profile.ProfileString = spec.Profile;
            pb.Material.MaterialString = spec.Material;
            pb.Name = spec.Name;
            pb.Class = spec.Class;
            pb.PartNumber.Prefix = string.IsNullOrEmpty(spec.PartPrefix) ? "B" : spec.PartPrefix;
            pb.PartNumber.StartNumber = spec.PartStartNumber > 0 ? spec.PartStartNumber : 1;
            pb.AssemblyNumber.Prefix = string.IsNullOrEmpty(spec.AssemblyPrefix) ? "BSM" : spec.AssemblyPrefix;
            pb.AssemblyNumber.StartNumber = spec.AssemblyStartNumber > 0 ? spec.AssemblyStartNumber : 1;
            pb.Position.Plane = MapPlane(spec.PlanePosition);
            pb.Position.Depth = MapDepth(spec.DepthPosition);
            pb.Position.Rotation = MapRotation(spec.Rotation);
            foreach (PolyBeamPointSpec pt in cleanPts)
            {
                Chamfer ch = pt.RoundingRadius > 0.1
                    ? new Chamfer(pt.RoundingRadius, 0, Chamfer.ChamferTypeEnum.CHAMFER_ROUNDING)
                    : null;
                pb.AddContourPoint(new ContourPoint(new TPoint(pt.Point.X, pt.Point.Y, pt.Point.Z), ch));
            }
            return Track(pb, pb.Insert());
        }

        private static Position.PlaneEnum MapPlane(BeamPlane p)
        {
            switch (p)
            {
                case BeamPlane.Left: return Position.PlaneEnum.LEFT;
                case BeamPlane.Right: return Position.PlaneEnum.RIGHT;
                default: return Position.PlaneEnum.MIDDLE;
            }
        }

        private static Position.DepthEnum MapDepth(BeamDepth d)
        {
            switch (d)
            {
                case BeamDepth.Front: return Position.DepthEnum.FRONT;
                case BeamDepth.Behind: return Position.DepthEnum.BEHIND;
                default: return Position.DepthEnum.MIDDLE;
            }
        }

        private static Position.RotationEnum MapRotation(ProfileRotation r)
        {
            switch (r)
            {
                case ProfileRotation.Front: return Position.RotationEnum.FRONT;
                case ProfileRotation.Below: return Position.RotationEnum.BELOW;
                case ProfileRotation.Back: return Position.RotationEnum.BACK;
                default: return Position.RotationEnum.TOP;
            }
        }

        private static void RecordGroup(
            string group, bool isMain, string parentGroup, bool asSubAssembly, bool asSiteWeld,
            ModelObject obj,
            Dictionary<string, ModelObject> groupMain,
            Dictionary<string, List<ModelObject>> groupSecondaries,
            List<KeyValuePair<string, string>> subAssemblyLinks,
            List<KeyValuePair<string, string>> siteWeldLinks)
        {
            if (string.IsNullOrEmpty(group)) return;
            Part trackPart = obj as Part;
            if (trackPart != null)
            {
                try { _partToGroup[trackPart.Identifier.ID] = group; _allParts.Add(trackPart); } catch { }
            }
            if (isMain)
            {
                groupMain[group] = obj;
                if (!string.IsNullOrEmpty(parentGroup))
                {
                    if (asSubAssembly)
                        subAssemblyLinks.Add(new KeyValuePair<string, string>(group, parentGroup));
                    else if (asSiteWeld)
                        siteWeldLinks.Add(new KeyValuePair<string, string>(group, parentGroup));
                }
            }
            else
            {
                List<ModelObject> list;
                if (!groupSecondaries.TryGetValue(group, out list))
                {
                    list = new List<ModelObject>();
                    groupSecondaries[group] = list;
                }
                list.Add(obj);
            }
        }

        private static bool InsertBoltGroup(BoltSpec bs, Part primary, Part secondary)
        {
            if (bs.FirstPosition.DistanceTo(bs.SecondPosition) < 1.0) return false;
            string[] standards = new[]
            {
                string.IsNullOrEmpty(bs.BoltStandard) ? "8.8XOX" : bs.BoltStandard,
                "8.8XOX",
                "DIN933",
                "A325N",
                "UNDEFINED"
            };

            foreach (string std in standards)
            {
                try
                {
                    var bg = new BoltXYList();
                    bg.PartToBoltTo = primary;
                    bg.PartToBeBolted = secondary;
                    bg.FirstPosition = new TPoint(bs.FirstPosition.X, bs.FirstPosition.Y, bs.FirstPosition.Z);
                    bg.SecondPosition = new TPoint(bs.SecondPosition.X, bs.SecondPosition.Y, bs.SecondPosition.Z);
                    bg.BoltSize = bs.BoltSize > 0 ? bs.BoltSize : 16.0;
                    bg.BoltStandard = std;
                    bg.Tolerance = bs.Tolerance >= 0 ? bs.Tolerance : 2.0;
                    bg.CutLength = bs.CutLength > 10.0 ? bs.CutLength : 80.0;
                    bg.Bolt = bs.CreateBolts;
                    bg.BoltType = BoltGroup.BoltTypeEnum.BOLT_TYPE_SITE;
                    bg.Position.Plane = Position.PlaneEnum.MIDDLE;
                    bg.Position.Depth = Position.DepthEnum.MIDDLE;
                    bg.Position.Rotation = MapRotation(bs.Rotation);

                    int count = Math.Min(bs.DistX.Count, bs.DistY.Count);
                    for (int i = 0; i < count; i++)
                    {
                        bg.AddBoltDistX(bs.DistX[i]);
                        bg.AddBoltDistY(bs.DistY[i]);
                    }
                    if (bg.Insert())
                    {
                        if (std != standards[0]) _otherStandards.Add(std);
                        return true;
                    }
                }
                catch { }
            }
            return false;
        }

        private static bool CreateShopWeld(ModelObject main, ModelObject secondary, bool connectAssemblies)
        {
            var weld = new Weld
            {
                MainObject = main,
                SecondaryObject = secondary,
                ShopWeld = true,
                ConnectAssemblies = connectAssemblies,
                SizeAbove = 4.0,
                TypeAbove = BaseWeld.WeldTypeEnum.WELD_TYPE_FILLET,
                AroundWeld = false
            };
            return weld.Insert();
        }

        private static bool CreateSiteWeld(ModelObject main, ModelObject secondary)
        {
            var weld = new Weld
            {
                MainObject = main,
                SecondaryObject = secondary,
                ShopWeld = false,
                ConnectAssemblies = false,
                SizeAbove = 4.0,
                TypeAbove = BaseWeld.WeldTypeEnum.WELD_TYPE_FILLET,
                AroundWeld = false
            };
            return weld.Insert();
        }

        private static void ApplyFitting(Beam beam, PlaneSpec ps)
        {
            if (ps == null) return;
            var fit = new Fitting
            {
                Father = beam,
                Plane = new Plane
                {
                    Origin = new TPoint(ps.Origin.X, ps.Origin.Y, ps.Origin.Z),
                    AxisX = new Vector(ps.AxisX.X, ps.AxisX.Y, ps.AxisX.Z),
                    AxisY = new Vector(ps.AxisY.X, ps.AxisY.Y, ps.AxisY.Z)
                }
            };
            if (!fit.Insert()) _cutsFailed++;
        }

        private static void ApplyCut(Beam beam, PlaneSpec ps)
        {
            if (ps == null) return;
            var cut = new CutPlane
            {
                Father = beam,
                Plane = new Plane
                {
                    Origin = new TPoint(ps.Origin.X, ps.Origin.Y, ps.Origin.Z),
                    AxisX = new Vector(ps.AxisX.X, ps.AxisX.Y, ps.AxisX.Z),
                    AxisY = new Vector(ps.AxisY.X, ps.AxisY.Y, ps.AxisY.Z)
                }
            };
            if (!cut.Insert()) _cutsFailed++;
        }
    }
}
