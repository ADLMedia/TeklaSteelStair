using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using StairCore.Engines;
using StairCore.Models;
using StairCore.Output;
using StairCore.Preview;
using StairProPlugin.Localization;
using StairProPlugin.Plugin;
using StairProPlugin.UI.Controls;
using Tekla.Structures.Dialog;
using Tekla.Structures.Dialog.UIControls;

namespace StairProPlugin.UI
{
    /// <summary>
    /// ONEMLI: Tekla FormBase.ScanTaggedControls() yalnizca form uzerindeki ALAN (field) olan kontrolleri baglar.
    /// Her girdi ve filtre CheckBox acikca sinif alani olarak tanimlanmalidir (StairProPluginData ile 1-1 eslesme).
    /// </summary>
    public class StairProPluginForm : PluginFormBase
    {
        protected class FieldBinding
        {
            public TabPage Tab;
            public Control Input;
            public CheckBox Filter;
            public Control Extra;
            public Label Label;
        }

        protected readonly Dictionary<string, FieldBinding> _fields = new Dictionary<string, FieldBinding>(StringComparer.OrdinalIgnoreCase);
        private readonly List<KeyValuePair<Control, string>> _i18nControls = new List<KeyValuePair<Control, string>>();
        protected readonly TabControl _tabs = new TabControl();
        private TabPage _tabGeo, _tabStr, _tabEndsCols, _tabPlatesBolts, _tabTrd, _tabMidLand, _tabTopLand;
        protected TabPage _tabRailing, _tabRailPosts, _tabRailInfill;
        private readonly PictureBox _picGeo = new PictureBox();
        private readonly PictureBox _picStr = new PictureBox();
        private readonly PictureBox _picEndsCols = new PictureBox();
        private readonly PictureBox _picPlatesBolts = new PictureBox();
        private readonly PictureBox _picTrd = new PictureBox();
        private readonly PictureBox _picMidLand = new PictureBox();
        private readonly PictureBox _picTopLand = new PictureBox();
        protected readonly PictureBox _picRailing = new PictureBox();
        private readonly PictureBox _picRailPosts = new PictureBox();
        private readonly PictureBox _picRailInfill = new PictureBox();
        protected ComboBox _cmbRlPreset;
        private Button _btnApplyRlPreset;
        private Label _lblRiserHint, _lblLang, _lblSummaryLine1, _lblSummaryLine2;
        private Button _btnApplyRecRiser;
        private ComboBox _cmbLang; // Yerel kullanici tercihi (Tekla attribute'u degil)
        private OkApplyModifyGetOnOffCancel _buttons;
        private SaveLoad _saveLoad;
        protected bool _loading;
        private bool _shownHandled;
        protected string _lang = "en";

        // --- Sekme 1: Genel Geometri ---
        private StairImageComboBox _cmbLayout;
        private ComboBox _cmbUseCustomElev, _cmbAutoRiser, _cmbAutoGoing, _cmbTopTread, _cmbAnchorMode;
        private TextBox _txtStartElev, _txtEndElev, _txtRiserCount, _txtStairWidth, _txtGoing, _txtFirstRiserAdd,
                        _txtFirstFlight, _txtLandingLength, _txtFlightGap;

        // --- Sekme 2: Limon Kirisleri ---
        private StairImageComboBox _cmbStringer;
        private ComboBox _cmbStrJoint, _cmbSupportType;
        private TextBox _txtStringerProfile, _txtStringerMaterial, _txtStringerClass, _txtStringerName;
        private ComboBox _cmbStringerRot;
        private TextBox _txtPedestalProfile, _txtPedestalMaterial, _txtPedestalClass, _txtPedestalName;
        private ComboBox _cmbPedestalRot;
        private TextBox _txtStrPartPre, _txtStrPartNo, _txtPedPartPre, _txtPedPartNo, _txtStrAsmPre, _txtStrAsmNo;
        private TextBox _txtSeatPlateThk, _txtSeatPlateChm, _txtSeatPlateGap, _txtSupportZGap, _txtEdgeOffset;
        private TextBox _txtPlateThickness, _txtPlateWidth, _txtPlateTopProj, _txtPlateWaist;

        // --- Sekme 3: Uc Detaylari & Kolonlar ---
        private StairImageComboBox _cmbPlStartSty, _cmbPlEndSty;
        private TextBox _txtPlStartExt, _txtPlStartZOff, _txtPlEndExt, _txtPlNotchH, _txtPlEndZOff;
        private ComboBox _cmbColMode, _cmbColRot;
        private TextBox _txtColBaseOff, _txtColProf, _txtColMat, _txtColCls, _txtColName,
                        _txtColPartPre, _txtColPartNo, _txtColAsmPre, _txtColAsmNo;

        // --- Sekme 4: Plakalar & Civatalar ---
        private ComboBox _cmbBasePltOn, _cmbStrTopConn, _cmbColBpOn, _cmbBoltMode;
        private TextBox _txtBasePltThk, _txtBasePltW, _txtBasePltL, _txtBpMat, _txtBpCls, _txtBpName, _txtBpPre, _txtBpNo;
        private TextBox _txtColBpThk, _txtColBpW, _txtColBpL, _txtColBpMat, _txtColBpCls, _txtColBpName, _txtColBpPre, _txtColBpNo;
        private TextBox _txtAngProf, _txtAngLen, _txtAngMat, _txtAngCls, _txtAngName, _txtAngPre, _txtAngNo;
        private TextBox _txtBoltStd, _txtBoltDia, _txtBoltTol, _txtBoltDistX, _txtBoltDistY, _txtBoltDel,
                        _txtColBoltX, _txtColBoltY, _txtColBoltDel;

        // --- Sekme 4: Basamaklar ---
        private StairImageComboBox _cmbTread;
        private ComboBox _cmbTreadCorner, _cmbWinderStiffDir, _cmbTreadCoverOn, _cmbTrdAsmMode;
        private TextBox _txtTreadProfile, _txtTreadMaterial, _txtTreadClass, _txtTreadName;
        private ComboBox _cmbTreadRot;
        private TextBox _txtStiffProfile, _txtStiffMaterial, _txtStiffClass, _txtStiffName;
        private ComboBox _cmbStiffRot;
        private TextBox _txtTrdPartPre, _txtTrdPartNo, _txtStfPartPre, _txtStfPartNo, _txtTrdAsmPre, _txtTrdAsmNo;
        private TextBox _txtStiffCount, _txtTreadNosing, _txtTrdSideGap, _txtUBentThick, _txtUBentFront, _txtUBentBack;
        private TextBox _txtTreadCoverThk, _txtTreadCoverGap, _txtTCovMat, _txtTCovCls, _txtTCovName, _txtTCovPre, _txtTCovNo;

        // --- Sekme 5: Ara Sahanlik ---
        private ComboBox _cmbLandCorner, _cmbLStfDir, _cmbLandPlateOn;
        private TextBox _txtLStfCount, _txtLandPlateThk, _txtLandPlateGap;
        private TextBox _txtLandProfile, _txtLandMaterial, _txtLandClass, _txtLandName;
        private ComboBox _cmbLandRot;
        private TextBox _txtLStfProfile, _txtLStfMaterial, _txtLStfClass, _txtLStfName;
        private ComboBox _cmbLStfRot;
        private TextBox _txtLndPartPre, _txtLndPartNo, _txtLStfPartPre, _txtLStfPartNo, _txtLndAsmPre, _txtLndAsmNo;
        private TextBox _txtLPltMat, _txtLPltCls, _txtLPltName, _txtLPltPre, _txtLPltNo;

        // --- Sekme 6: Ust Sahanlik ---
        private ComboBox _cmbTopLandOn, _cmbTLndCorner, _cmbTLStfDir, _cmbTLPltOn;
        private TextBox _txtTopLandLen, _txtTLStfCnt, _txtTLPltThk, _txtTLPltGap;
        private TextBox _txtTLndProf, _txtTLndMat, _txtTLndCls, _txtTLndName;
        private ComboBox _cmbTLndRot;
        private TextBox _txtTLStfProf, _txtTLStfMat, _txtTLStfCls, _txtTLStfName;
        private ComboBox _cmbTLStfRot;
        private TextBox _txtTLndPartPre, _txtTLndPartNo, _txtTLStfPre, _txtTLStfNo, _txtTLndAsmPre, _txtTLndAsmNo;
        private TextBox _txtTLPltMat, _txtTLPltCls, _txtTLPltName, _txtTLPltPre, _txtTLPltNo;

        // Korkuluk alanlari protected: SteelRailingForm turer, Tekla alan taramasi yalniz private olmayan devralinmis alanlari gorur
        // --- Sekme 8-10: Korkuluk V2.0 Profesyonel (SteelStairPro) ---
        private ComboBox _cmbRlLeftMode, _cmbRlRightMode, _cmbRailLandBack, _cmbRailTopSides, _cmbRailAsmMode;
        protected ComboBox _cmbRlTransMode, _cmbRailCorner, _cmbRailStartEnd, _cmbRailTopEnd, _cmbRlEndCaps;
        protected TextBox _txtRailFlightH, _txtRailLandH, _txtRlStartOff, _txtRlEndOff, _txtRailBendR, _txtRailEndExt;

        protected StairImageComboBox _cmbRlMountType;
        private ComboBox _cmbRlLandMount;
        protected ComboBox _cmbRlPostStyle, _cmbRlSpcMode, _cmbRlPostRot, _cmbRlBpCover, _cmbRlBoltMode;
        private TextBox _txtRlEveryNTrd;
        protected TextBox _txtRlPostProf, _txtRlPostMat, _txtRlPostCls, _txtRlPostName, _txtRlPostPre, _txtRlPostNo, _txtRlTwinGap, _txtRailPostSpc, _txtRlFixCnt,
                         _txtRlSpcList, _txtRlSideOff, _txtRlPostDrop, _txtRlPltThk, _txtRlPltW, _txtRlPltL, _txtRlPltMat, _txtRlPltCls, _txtRlPltName, _txtRlPltPre,
                         _txtRlPltNo, _txtRlBoltDia, _txtRlBoltX, _txtRlBoltY, _txtRlBoltDel;

        protected ComboBox _cmbRlRailMount, _cmbRailInfill, _cmbRlTopRot, _cmbRlMidRot, _cmbRlBalRot, _cmbRlBotRailOn, _cmbRlGrabOn, _cmbRailKickMode;
        private TextBox _txtRlBalPerStp;
        protected TextBox _txtRlTopProf, _txtRlTopMat, _txtRlTopCls, _txtRlTopName, _txtRlTopPre, _txtRlTopNo, _txtRlAsmPre, _txtRlAsmNo, _txtRlMidProf, _txtRlMidMat,
                         _txtRlMidCls, _txtRlMidName, _txtRlMidPre, _txtRlMidNo, _txtRlBalProf, _txtRlBalMat, _txtRlBalCls, _txtRlBalName, _txtRlBalPre, _txtRlBalNo,
                         _txtRailMidCnt, _txtRlMidHList, _txtRlBotClear, _txtRailBalGap, _txtRlGrabProf, _txtRlGrabOff, _txtRlGrabZOff, _txtRlPanFrmPrf, _txtRlPanThk,
                         _txtRlPanMat, _txtRlPanGap, _txtRlPanCls, _txtRailKickH, _txtRailKickThk, _txtRailKickGap, _txtRlKickCls, _txtRlKickName, _txtRlKickPre;

        // --- Tekla Modify filtre onay kutulari (StairProPluginData ile birebir 280 == 280 eslesme) ---
        private CheckBox _chkLayout, _chkUseCustomElev, _chkStartElev, _chkEndElev, _chkAutoRiser, _chkRiserCount,
                         _chkStairWidth, _chkGoing, _chkFirstRiserAdd, _chkAutoGoing, _chkTopTread, _chkFirstFlight, _chkLandingLength, _chkFlightGap, _chkAnchorMode;
        private CheckBox _chkStringer, _chkStrJoint, _chkSupportType, _chkStringerProfile, _chkStringerMaterial, _chkStringerRot, _chkStringerClass, _chkStringerName,
                         _chkPedestalProfile, _chkPedestalMaterial, _chkPedestalRot, _chkPedestalClass, _chkPedestalName,
                         _chkStrPartPre, _chkStrPartNo, _chkPedPartPre, _chkPedPartNo, _chkStrAsmPre, _chkStrAsmNo,
                         _chkSeatPlateThk, _chkSeatPlateChm, _chkSeatPlateGap, _chkSupportZGap, _chkEdgeOffset,
                         _chkPlateThickness, _chkPlateWidth, _chkPlateTopProj, _chkPlateWaist;
        private CheckBox _chkPlStartSty, _chkPlStartExt, _chkPlStartZOff, _chkPlEndSty, _chkPlEndExt, _chkPlNotchH, _chkPlEndZOff,
                         _chkBasePltOn, _chkStrTopConn, _chkBasePltThk, _chkBasePltW, _chkBasePltL,
                         _chkBpMat, _chkBpCls, _chkBpName, _chkBpPre, _chkBpNo,
                         _chkColBpOn, _chkColBpThk, _chkColBpW, _chkColBpL, _chkColBpMat, _chkColBpCls, _chkColBpName, _chkColBpPre, _chkColBpNo,
                         _chkAngProf, _chkAngLen, _chkAngMat, _chkAngCls, _chkAngName, _chkAngPre, _chkAngNo,
                         _chkBoltMode, _chkBoltStd, _chkBoltDia, _chkBoltTol, _chkBoltDistX, _chkBoltDistY, _chkBoltDel,
                         _chkColBoltX, _chkColBoltY, _chkColBoltDel,
                         _chkColMode, _chkColBaseOff, _chkColProf, _chkColMat, _chkColRot, _chkColCls, _chkColName,
                         _chkColPartPre, _chkColPartNo, _chkColAsmPre, _chkColAsmNo;
        private CheckBox _chkTread, _chkTrdAsmMode, _chkTreadCorner, _chkWinderStiffDir,
                         _chkTreadProfile, _chkTreadMaterial, _chkTreadRot, _chkTreadClass, _chkTreadName,
                         _chkStiffProfile, _chkStiffMaterial, _chkStiffRot, _chkStiffClass, _chkStiffName,
                         _chkTrdPartPre, _chkTrdPartNo, _chkStfPartPre, _chkStfPartNo, _chkTrdAsmPre, _chkTrdAsmNo,
                         _chkStiffCount, _chkTreadNosing, _chkTrdSideGap, _chkUBentThick, _chkUBentFront, _chkUBentBack,
                         _chkTreadCoverOn, _chkTreadCoverThk, _chkTreadCoverGap, _chkTCovMat, _chkTCovCls, _chkTCovName, _chkTCovPre, _chkTCovNo;
        private CheckBox _chkLandCorner, _chkLStfCount, _chkLStfDir, _chkLandPlateOn, _chkLandPlateThk, _chkLandPlateGap,
                         _chkLandProfile, _chkLandMaterial, _chkLandRot, _chkLandClass, _chkLandName,
                         _chkLStfProfile, _chkLStfMaterial, _chkLStfRot, _chkLStfClass, _chkLStfName,
                         _chkLndPartPre, _chkLndPartNo, _chkLStfPartPre, _chkLStfPartNo, _chkLndAsmPre, _chkLndAsmNo,
                         _chkLPltMat, _chkLPltCls, _chkLPltName, _chkLPltPre, _chkLPltNo;
        private CheckBox _chkTopLandOn, _chkTopLandLen, _chkTLndCorner, _chkTLStfCnt, _chkTLStfDir, _chkTLPltOn, _chkTLPltThk, _chkTLPltGap,
                         _chkTLndProf, _chkTLndMat, _chkTLndRot, _chkTLndCls, _chkTLndName,
                         _chkTLStfProf, _chkTLStfMat, _chkTLStfRot, _chkTLStfCls, _chkTLStfName,
                         _chkTLndPartPre, _chkTLndPartNo, _chkTLStfPre, _chkTLStfNo, _chkTLndAsmPre, _chkTLndAsmNo,
                         _chkTLPltMat, _chkTLPltCls, _chkTLPltName, _chkTLPltPre, _chkTLPltNo;
        private CheckBox _chkRlLeftMode, _chkRlRightMode, _chkRlEveryNTrd, _chkRlLandMount, _chkRlBalPerStp, _chkRailLandBack, _chkRailTopSides, _chkRailAsmMode;
        protected CheckBox _chkRlTransMode, _chkRlStartOff, _chkRlEndOff, _chkRlSpcMode, _chkRlFixCnt, _chkRlSpcList, _chkRlPostStyle, _chkRlTwinGap, _chkRlPostRot,
                         _chkRlTopRot, _chkRlMidRot, _chkRlBalRot, _chkRlBpCover, _chkRlRailMount, _chkRlBotRailOn, _chkRlBotClear, _chkRlMidHList, _chkRlGrabOn,
                         _chkRlGrabProf, _chkRlGrabOff, _chkRlGrabZOff, _chkRlEndCaps, _chkRlPanFrmPrf, _chkRlPanThk, _chkRlPanMat, _chkRlPanGap, _chkRlPanCls,
                         _chkRailInfill, _chkRailFlightH, _chkRailLandH, _chkRailPostSpc, _chkRailMidCnt, _chkRailBalGap, _chkRailCorner, _chkRailBendR,
                         _chkRailStartEnd, _chkRailTopEnd, _chkRailEndExt, _chkRailKickMode, _chkRailKickH, _chkRailKickThk, _chkRailKickGap, _chkRlKickCls,
                         _chkRlKickName, _chkRlKickPre, _chkRlTopProf, _chkRlTopMat, _chkRlTopCls, _chkRlTopName, _chkRlTopPre, _chkRlTopNo, _chkRlAsmPre, _chkRlAsmNo,
                         _chkRlMidProf, _chkRlMidMat, _chkRlMidCls, _chkRlMidName, _chkRlMidPre, _chkRlMidNo, _chkRlPostProf, _chkRlPostMat, _chkRlPostCls,
                         _chkRlPostName, _chkRlPostPre, _chkRlPostNo, _chkRlBalProf, _chkRlBalMat, _chkRlBalCls, _chkRlBalName, _chkRlBalPre, _chkRlBalNo,
                         _chkRlMountType, _chkRlSideOff, _chkRlPostDrop, _chkRlPltThk, _chkRlPltW, _chkRlPltL, _chkRlPltMat, _chkRlPltCls, _chkRlPltName, _chkRlPltPre,
                         _chkRlPltNo, _chkRlBoltMode, _chkRlBoltDia, _chkRlBoltX, _chkRlBoltY, _chkRlBoltDel;

        public StairProPluginForm()
        {
            _lang = UserDefaultsStore.GetLanguage();

            Name = "StairProPluginForm";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            ClientSize = new Size(980, 656);
            Font = new Font("Segoe UI", 9f);
            StartPosition = FormStartPosition.CenterScreen;

            RegisterPropertyBinding(typeof(StairImageComboBox), "SelectedIndex");
            RegisterPropertyBinding(typeof(ComboBox), "SelectedIndex");

            _saveLoad = new SaveLoad { Name = "saveLoad", Location = new Point(8, 4) };
            _saveLoad.AttributesSaved += delegate { SaveCurrentAsUserDefaults(true); };
            _saveLoad.AttributesSavedAs += delegate { SaveCurrentAsUserDefaults(true); };
            _saveLoad.AttributesLoaded += delegate
            {
                FillEmptyControlsUiOnly(null);
                SyncPickedElevationsIfPassive();
                UpdateFieldStates();
                UpdateRiserHint();
                UpdateSchematics();
            };
            Controls.Add(_saveLoad);

            _tabs.Name = "tabs";
            _tabs.Location = new Point(8, 38);
            _tabs.Size = new Size(964, 558);
            _tabs.SelectedIndexChanged += delegate
            {
                if (_loading) return;
                // Yalnizca yeni acilan sekmedeki bos kutulari UI'da doldur (ASLA SetAttributeValue cagirma!)
                FillEmptyControlsUiOnly(_tabs.SelectedTab);
                UpdateFieldStates();
            };
            Controls.Add(_tabs);

            BuildGeometryTab();
            BuildStringerTab();
            BuildEndsAndColumnsTab();
            BuildPlatesAndBoltsTab();
            BuildTreadTab();
            BuildMidLandingTab();
            BuildTopLandingTab();
            BuildRailingTab();
            BuildRailingPostsTab();
            BuildRailingInfillTab();

            _buttons = new OkApplyModifyGetOnOffCancel { Name = "buttons", Location = new Point(8, 604) };
            _buttons.OkClicked += delegate
            {
                PushAllValuesToManager();
                SaveCurrentAsUserDefaults(true);
                Apply();
                Close();
            };
            _buttons.ApplyClicked += delegate
            {
                PushAllValuesToManager();
                SaveCurrentAsUserDefaults(true);
                Apply();
            };
            _buttons.ModifyClicked += delegate
            {
                PushAllValuesToManager();
                SaveCurrentAsUserDefaults(true);
                Modify();
            };
            _buttons.GetClicked += delegate
            {
                Get();
                FillEmptyControlsUiOnly(null);
                SyncPickedElevationsIfPassive();
                UpdateFieldStates();
                UpdateRiserHint();
                UpdateSchematics();
            };
            _buttons.OnOffClicked += delegate { ToggleSelection(); };
            _buttons.CancelClicked += delegate { Close(); };
            Controls.Add(_buttons);

            // Sag alt: Dil secici (Ana dil: English, 2. dil: Turkce — kalici kayitli)
            _lblLang = new Label { Location = new Point(784, 613), Size = new Size(64, 20), TextAlign = ContentAlignment.MiddleRight };
            Controls.Add(_lblLang);
            _cmbLang = new ComboBox
            {
                Name = "cmbUiLanguage",
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(852, 610),
                Size = new Size(118, 24)
            };
            _cmbLang.Items.AddRange(new object[] { "English", "Türkçe" });
            _cmbLang.SelectedIndex = string.Equals(_lang, "tr", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            _cmbLang.SelectedIndexChanged += delegate
            {
                if (_loading) return;
                _lang = _cmbLang.SelectedIndex == 1 ? "tr" : "en";
                UserDefaultsStore.SaveLanguage(_lang);
                ApplyLanguage();
            };
            Controls.Add(_cmbLang);

            BuildPreview();

            // InitializeForm() burada CAGRILMAZ: Tekla veri deposunu atadiktan sonra kendisi cagirir.
            FormInitialized += OnFormInitializedHandler;
            AttributesLoadedFromModel += delegate
            {
                FillEmptyControlsUiOnly(null);
                SyncPickedElevationsIfPassive();
                UpdateFieldStates();
                UpdateRiserHint();
                UpdateSchematics();
            };
            Shown += delegate
            {
                if (_shownHandled) return;
                _shownHandled = true;
                BeginInvoke((MethodInvoker)delegate
                {
                    FillEmptyControlsUiOnly(null);
                    SyncPickedElevationsIfPassive();
                    EnsureFiltersChecked();
                    UpdateFieldStates();
                    UpdateRiserHint();
                    UpdateSchematics();
                });
                var tmr = new Timer { Interval = 250 };
                tmr.Tick += delegate
                {
                    tmr.Stop();
                    tmr.Dispose();
                    if (IsDisposed) return;
                    FillEmptyControlsUiOnly(null);
                    SyncPickedElevationsIfPassive();
                    UpdateFieldStates();
                    UpdateRiserHint();
                };
                tmr.Start();
            };

            ApplyLanguage();
            UpdateFieldStates();
            UpdateRiserHint();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FillEmptyControlsUiOnly(null);
            SyncPickedElevationsIfPassive();
            EnsureFiltersChecked();
            UpdateFieldStates();
            UpdateRiserHint();
            UpdateSchematics();
        }

        protected virtual string T(string key) { return UiStrings.T(_lang, key); }

        /// <summary>Son kullanilan degerlerin dosyasi; her pencerenin kendi dosyasi var.</summary>
        protected virtual string StoreFile { get { return UserDefaultsStore.StairFile; } }

        // ============================================================
        // CANLI ONIZLEME (sagda acilip kapanan bolme)
        // ============================================================
        private const int BaseWidth = 980, PreviewWidth = 440;
        protected StairPreviewPanel _preview;
        private Button _btnPreview;
        private Timer _previewTimer;
        private bool _previewOn;
        private Label _lblFirstRiser;

        private void BuildPreview()
        {
            _btnPreview = new Button { Name = "btnPreview", Location = new Point(868, 8), Size = new Size(104, 25), Font = Font };
            _btnPreview.Click += delegate
            {
                bool on = !_previewOn;
                ShowPreview(on);
                UserDefaultsStore.SavePreviewVisible(on);
            };
            Controls.Add(_btnPreview);
            _btnPreview.BringToFront();
            _preview = new StairPreviewPanel { Name = "stairPreview", Location = new Point(BaseWidth, 8), Size = new Size(PreviewWidth - 12, 628), Visible = false };
            Controls.Add(_preview);

            // Yazarken her tusta degil, kisa bir duraklamadan sonra hesaplanir
            _previewTimer = new Timer { Interval = 300 };
            _previewTimer.Tick += delegate { _previewTimer.Stop(); RefreshPreview(); };
            Disposed += delegate { _previewTimer.Dispose(); };
            foreach (var kv in _fields) WatchForPreview(kv.Value.Input);
            // Kucuk ekranda pencere tasmasin: ilk acilista yalnizca yer varsa gosterilir
            int fits = Screen.PrimaryScreen.WorkingArea.Width >= BaseWidth + PreviewWidth + 60 ? 1 : 0;
            ShowPreview(UserDefaultsStore.GetInt(UserDefaultsStore.Load(), "ShowPreview", fits) == 1);
        }

        protected void WatchForPreview(Control input)
        {
            input.TextChanged += delegate { QueuePreview(); };
            var cb = input as ComboBox;
            if (cb != null) cb.SelectedIndexChanged += delegate { QueuePreview(); };
        }

        private void ShowPreview(bool on)
        {
            _previewOn = on;
            _preview.Visible = on;
            ClientSize = new Size(on ? BaseWidth + PreviewWidth : BaseWidth, ClientSize.Height);
            _btnPreview.Text = T(on ? "PrvHide" : "PrvShow");
            if (on) QueuePreview();
        }

        protected void QueuePreview()
        {
            if (_previewTimer == null || !_previewOn) return;
            _previewTimer.Stop();
            _previewTimer.Start();
        }

        protected static bool IsUnsetValue(object v)
        {
            if (v is int) return (int)v == int.MinValue;
            if (v is double) return (double)v == double.MinValue;
            return string.IsNullOrEmpty(v as string);
        }

        /// <summary>Kutulardaki degerler; Tekla'nin veri deposuna dokunmaz.</summary>
        protected TData ReadControls<TData>() where TData : class, new()
        {
            var data = new TData();
            foreach (System.Reflection.FieldInfo f in typeof(TData).GetFields())
            {
                FieldBinding fb;
                _fields.TryGetValue(f.Name, out fb);
                Control c = fb != null ? fb.Input : null;
                var cb = c as ComboBox;
                if (f.FieldType == typeof(int))
                {
                    int n;
                    f.SetValue(data, cb != null ? (cb.SelectedIndex < 0 ? int.MinValue : cb.SelectedIndex) : (c != null && TryParseInt(c.Text, out n) ? n : int.MinValue));
                }
                else if (f.FieldType == typeof(double))
                {
                    double v;
                    f.SetValue(data, c != null && TryParseDouble(c.Text, out v) ? v : double.MinValue);
                }
                else if (f.FieldType == typeof(string)) f.SetValue(data, c != null ? c.Text.Trim() : "");
            }
            return data;
        }

        protected virtual StairGeometryResult Calculate(List<string> lines, out Func<StairGeometryResult, PreviewScene> scene)
        {
            double z1, z2;
            if (!TryGetEffectiveElevations(out z1, out z2)) { z1 = 0; z2 = ParameterMapper.DefaultRise; }
            var notes = new List<string>();
            int filled;
            StairParameters sp = new ParameterMapper(IsUnsetValue).Map(ReadControls<StairProPluginData>(), z1, z2, 1000.0, notes, out filled);
            if (sp.AutoGoingFromSpan) { sp.AutoGoingFromSpan = false; lines.Add(T("PrvAutoGoing")); }
            scene = delegate(StairGeometryResult x) { return PreviewScene.Build(x, sp.StairWidth); };
            return StairGeometryEngine.Build(sp);
        }

        protected virtual string InfoLine(StairGeometryResult r)
        {
            return string.Format(CultureInfo.InvariantCulture, T("PrvInfoFmt"), r.RiserCount, r.RiserHeight, r.TotalRun, r.Beams.Count + r.Plates.Count + r.PolyBeams.Count);
        }

        private void RefreshPreview()
        {
            if (IsDisposed || !_previewOn) return;
            bool tr = string.Equals(_lang, "tr", StringComparison.OrdinalIgnoreCase);
            _preview.SetTexts(T("PrvIso"), T("PrvSide"), T("PrvPlan"));
            try
            {
                var lines = new List<string>();
                Func<StairGeometryResult, PreviewScene> scene;
                StairGeometryResult r = Calculate(lines, out scene);
                foreach (string s in r.Errors) lines.Add(NoticeText.Localize(s, tr));
                foreach (string s in r.Warnings) lines.Add(NoticeText.Localize(s, tr));
                Color color = !r.Success ? Color.FromArgb(190, 30, 30) : (lines.Count > 0 ? Color.FromArgb(170, 90, 0) : Color.FromArgb(20, 122, 65));
                string info = r.Success
                    ? InfoLine(r)
                    : "";
                _preview.ShowScene(scene(r), info, lines.Count > 0 ? "• " + string.Join("\n• ", lines.ToArray()) : T("PrvOk"), color);
            }
            catch (Exception ex)
            {
                // Onizleme hatasi pencereyi ya da modeli etkilemesin
                _preview.ShowScene(new PreviewScene(), "", ex.Message, Color.FromArgb(190, 30, 30));
            }
        }

        private void OnFormInitializedHandler(object sender, EventArgs e)
        {
            FillEmptyControlsUiOnly(null);
            SyncPickedElevationsIfPassive();
            EnsureFiltersChecked();
            UpdateFieldStates();
            UpdateRiserHint();
            UpdateSchematics();
        }

        // ---------- yardimcilar ----------
        private TabPage NewTab(string key)
        {
            var t = new TabPage(T(key)) { BackColor = SystemColors.Control };
            _tabs.TabPages.Add(t);
            return t;
        }

        protected Label AddLocalizedLabel(Control parent, string key, int x, int y, int w, int h, Font font)
        {
            var lbl = new Label { Text = T(key), Location = new Point(x, y), Size = new Size(w, h), Font = font ?? Font };
            parent.Controls.Add(lbl);
            _i18nControls.Add(new KeyValuePair<Control, string>(lbl, key));
            return lbl;
        }

        protected GroupBox AddLocalizedGroup(TabPage tab, string key, int x, int y, int w, int h)
        {
            var grp = new GroupBox
            {
                Text = T(key),
                Location = new Point(x, y),
                Size = new Size(w, h),
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold)
            };
            tab.Controls.Add(grp);
            _i18nControls.Add(new KeyValuePair<Control, string>(grp, key));
            return grp;
        }

        private CheckBox MakeFilter(Control parent, string attr, int x, int y)
        {
            var chk = new CheckBox { Name = "chk_" + attr, Checked = true, Location = new Point(x, y), Size = new Size(16, 16) };
            parent.Controls.Add(chk);
            structuresExtender.SetAttributeName(chk, attr);
            structuresExtender.SetIsFilter(chk, true);
            return chk;
        }

        private void BindControl(Control c, string attr, string type, string bindProp)
        {
            c.Name = attr;
            structuresExtender.SetAttributeName(c, attr);
            structuresExtender.SetAttributeTypeName(c, type);
            structuresExtender.SetBindPropertyName(c, bindProp);
        }

        private void Reg(string attr, TabPage tab, Label lbl, Control input, CheckBox chk, Control extra)
        {
            _fields[attr] = new FieldBinding { Tab = tab, Label = lbl, Input = input, Filter = chk, Extra = extra };
        }

        private void AddRowText(TabPage tab, Control parent, ref TextBox tb, ref CheckBox chk, string labelKey, string attr, string type, int y, string def, int width)
        {
            chk = MakeFilter(parent, attr, 10, y + 3);
            Label lbl = AddLocalizedLabel(parent, labelKey, 30, y + 4, 174, 19, Font);
            tb = new TextBox { Location = new Point(208, y), Size = new Size(width, 22), Text = def, Font = Font };
            parent.Controls.Add(tb);
            BindControl(tb, attr, type, "Text");
            Reg(attr, tab, lbl, tb, chk, null);
        }

        private void AddRowCombo(TabPage tab, Control parent, ref ComboBox cb, ref CheckBox chk, string labelKey, string attr, int y, string[] items, int defIdx, int width)
        {
            chk = MakeFilter(parent, attr, 10, y + 3);
            Label lbl = AddLocalizedLabel(parent, labelKey, 30, y + 4, 174, 19, Font);
            cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(208, y), Size = new Size(width, 22), Font = Font };
            cb.Items.AddRange(items);
            cb.SelectedIndex = defIdx;
            parent.Controls.Add(cb);
            BindControl(cb, attr, "Integer", "SelectedIndex");
            Reg(attr, tab, lbl, cb, chk, null);
        }

        private void AddRowImgCombo(TabPage tab, Control parent, ref StairImageComboBox cb, ref CheckBox chk, string labelKey, string attr, int y, int lblW = 174, int cbX = 208, int cbW = 258)
        {
            chk = MakeFilter(parent, attr, 10, y + 14);
            Label lbl = AddLocalizedLabel(parent, labelKey, 30, y + 14, lblW, 20, Font);
            cb = new StairImageComboBox { Location = new Point(cbX, y), Size = new Size(cbW, 44) };
            parent.Controls.Add(cb);
            BindControl(cb, attr, "Integer", "SelectedIndex");
            Reg(attr, tab, lbl, cb, chk, null);
        }

        protected void AddInlineCombo(TabPage tab, Control parent, ref ComboBox cb, ref CheckBox chk, string labelKey, string attr, int x, int y, int lblW, int cbW, string[] items, int defIdx)
        {
            chk = MakeFilter(parent, attr, x, y + 3);
            Label lbl = AddLocalizedLabel(parent, labelKey, x + 18, y + 4, lblW, 18, Font);
            cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(x + 20 + lblW, y), Size = new Size(cbW, 22), Font = Font };
            cb.Items.AddRange(items);
            cb.SelectedIndex = defIdx;
            parent.Controls.Add(cb);
            BindControl(cb, attr, "Integer", "SelectedIndex");
            Reg(attr, tab, lbl, cb, chk, null);
        }

        protected void AddInlineText(TabPage tab, Control parent, ref TextBox tb, ref CheckBox chk, string labelKey, string attr, string type, int x, int y, int lblW, int tbW, string def)
        {
            chk = MakeFilter(parent, attr, x, y + 3);
            Label lbl = AddLocalizedLabel(parent, labelKey, x + 18, y + 4, lblW, 18, Font);
            tb = new TextBox { Location = new Point(x + 20 + lblW, y), Size = new Size(tbW, 22), Text = def, Font = Font };
            parent.Controls.Add(tb);
            BindControl(tb, attr, type, "Text");
            Reg(attr, tab, lbl, tb, chk, null);
        }

        private void AddPartTableHeaders(Control parent, int y)
        {
            var hdrFont = new Font("Segoe UI", 8.1f, FontStyle.Bold);
            AddLocalizedLabel(parent, "ColElement", 8, y, 66, 16, hdrFont);
            AddLocalizedLabel(parent, "ColProfile", 78, y, 146, 16, hdrFont);
            AddLocalizedLabel(parent, "ColMaterial", 238, y, 88, 16, hdrFont);
            AddLocalizedLabel(parent, "ColRotation", 336, y, 92, 16, hdrFont);
            AddLocalizedLabel(parent, "ColClass", 438, y, 48, 16, hdrFont);
            AddLocalizedLabel(parent, "ColName", 492, y, 96, 16, hdrFont);
            AddLocalizedLabel(parent, "ColPartPos", 600, y, 146, 16, hdrFont);
            AddLocalizedLabel(parent, "ColAsmPos", 760, y, 164, 16, hdrFont);
        }

        private void AddFullPartRow(
            TabPage tab, Control parent, int y, string rowKey,
            ref TextBox tbProf, ref CheckBox chkProf, string attrProf, string defProf,
            ref TextBox tbMat, ref CheckBox chkMat, string attrMat, string defMat,
            ref ComboBox cbRot, ref CheckBox chkRot, string attrRot,
            ref TextBox tbCls, ref CheckBox chkCls, string attrCls, string defCls,
            ref TextBox tbName, ref CheckBox chkName, string attrName, string defName,
            ref TextBox tbPartPre, ref CheckBox chkPartPre, string attrPartPre, string defPartPre,
            ref TextBox tbPartNo, ref CheckBox chkPartNo, string attrPartNo, string defPartNo,
            bool hasAsm,
            ref TextBox tbAsmPre, ref CheckBox chkAsmPre, string attrAsmPre, string defAsmPre,
            ref TextBox tbAsmNo, ref CheckBox chkAsmNo, string attrAsmNo, string defAsmNo)
        {
            Label lbl = AddLocalizedLabel(parent, rowKey, 8, y + 4, 68, 18, Font);

            // Profil + "..." (ProfileCatalog)
            chkProf = MakeFilter(parent, attrProf, 78, y + 3);
            tbProf = new TextBox { Location = new Point(96, y), Size = new Size(106, 22), Text = defProf, Font = Font };
            parent.Controls.Add(tbProf);
            BindControl(tbProf, attrProf, "String", "Text");
            TextBox profBox = tbProf;
            var pCat = new ProfileCatalog { Name = attrProf + "Cat", Location = new Point(204, y - 1), Size = new Size(26, 23) };
#if !TEKLA_19
            pCat.ButtonText = "...";
#endif
            pCat.SelectClicked += delegate { pCat.SelectedProfile = profBox.Text; };
            pCat.SelectionDone += delegate { profBox.Text = pCat.SelectedProfile; };
            parent.Controls.Add(pCat);
            Reg(attrProf, tab, lbl, tbProf, chkProf, pCat);

            // Malzeme (sade TextBox)
            chkMat = MakeFilter(parent, attrMat, 238, y + 3);
            tbMat = new TextBox { Location = new Point(256, y), Size = new Size(72, 22), Text = defMat, Font = Font };
            parent.Controls.Add(tbMat);
            BindControl(tbMat, attrMat, "String", "Text");
            Reg(attrMat, tab, null, tbMat, chkMat, null);

            // Aci / Yon (Rotation)
            chkRot = MakeFilter(parent, attrRot, 336, y + 3);
            cbRot = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(354, y), Size = new Size(78, 22), Font = Font };
            cbRot.Items.AddRange(new object[] { T("Rot0"), T("Rot1"), T("Rot2"), T("Rot3") });
            cbRot.SelectedIndex = 0;
            parent.Controls.Add(cbRot);
            BindControl(cbRot, attrRot, "Integer", "SelectedIndex");
            Reg(attrRot, tab, null, cbRot, chkRot, null);

            // Sinif (Class)
            chkCls = MakeFilter(parent, attrCls, 438, y + 3);
            tbCls = new TextBox { Location = new Point(456, y), Size = new Size(30, 22), Text = defCls, Font = Font };
            parent.Controls.Add(tbCls);
            BindControl(tbCls, attrCls, "String", "Text");
            Reg(attrCls, tab, null, tbCls, chkCls, null);

            // Ad (Name)
            chkName = MakeFilter(parent, attrName, 492, y + 3);
            tbName = new TextBox { Location = new Point(510, y), Size = new Size(80, 22), Text = defName, Font = Font };
            parent.Controls.Add(tbName);
            BindControl(tbName, attrName, "String", "Text");
            Reg(attrName, tab, null, tbName, chkName, null);

            // Parca Pozu (Part Prefix / Start No)
            chkPartPre = MakeFilter(parent, attrPartPre, 600, y + 3);
            tbPartPre = new TextBox { Location = new Point(618, y), Size = new Size(48, 22), Text = defPartPre, Font = Font };
            parent.Controls.Add(tbPartPre);
            BindControl(tbPartPre, attrPartPre, "String", "Text");
            Reg(attrPartPre, tab, null, tbPartPre, chkPartPre, null);

            chkPartNo = MakeFilter(parent, attrPartNo, 672, y + 3);
            tbPartNo = new TextBox { Location = new Point(690, y), Size = new Size(44, 22), Text = defPartNo, Font = Font };
            parent.Controls.Add(tbPartNo);
            BindControl(tbPartNo, attrPartNo, "Integer", "Text");
            Reg(attrPartNo, tab, null, tbPartNo, chkPartNo, null);

            // Montaj Pozu (Assembly Prefix / Start No)
            if (hasAsm)
            {
                chkAsmPre = MakeFilter(parent, attrAsmPre, 760, y + 3);
                tbAsmPre = new TextBox { Location = new Point(778, y), Size = new Size(52, 22), Text = defAsmPre, Font = Font };
                parent.Controls.Add(tbAsmPre);
                BindControl(tbAsmPre, attrAsmPre, "String", "Text");
                Reg(attrAsmPre, tab, null, tbAsmPre, chkAsmPre, null);

                chkAsmNo = MakeFilter(parent, attrAsmNo, 836, y + 3);
                tbAsmNo = new TextBox { Location = new Point(854, y), Size = new Size(44, 22), Text = defAsmNo, Font = Font };
                parent.Controls.Add(tbAsmNo);
                BindControl(tbAsmNo, attrAsmNo, "Integer", "Text");
                Reg(attrAsmNo, tab, null, tbAsmNo, chkAsmNo, null);
            }
        }

        private void AddCoverPlateRow(
            TabPage tab, Control parent, int y,
            ref TextBox tbThk, ref CheckBox chkThk, string attrThk, string defThk,
            ref TextBox tbGap, ref CheckBox chkGap, string attrGap, string defGap,
            ref TextBox tbMat, ref CheckBox chkMat, string attrMat, string defMat,
            ref ComboBox cbOn, ref CheckBox chkOn, string attrOn, int defOn,
            ref TextBox tbCls, ref CheckBox chkCls, string attrCls, string defCls,
            ref TextBox tbName, ref CheckBox chkName, string attrName, string defName,
            ref TextBox tbPre, ref CheckBox chkPre, string attrPre, string defPre,
            ref TextBox tbNo, ref CheckBox chkNo, string attrNo, string defNo)
        {
            Label lbl = AddLocalizedLabel(parent, "RowCover", 8, y + 4, 68, 18, Font);

            chkThk = MakeFilter(parent, attrThk, 78, y + 3);
            tbThk = new TextBox { Location = new Point(96, y), Size = new Size(44, 22), Text = defThk, Font = Font };
            parent.Controls.Add(tbThk);
            BindControl(tbThk, attrThk, "Distance", "Text");
            Reg(attrThk, tab, lbl, tbThk, chkThk, null);

            var lblG = new Label { Text = "±", Location = new Point(142, y + 3), Size = new Size(14, 18), Font = Font, TextAlign = ContentAlignment.MiddleCenter };
            parent.Controls.Add(lblG);

            chkGap = MakeFilter(parent, attrGap, 158, y + 3);
            tbGap = new TextBox { Location = new Point(176, y), Size = new Size(52, 22), Text = defGap, Font = Font };
            parent.Controls.Add(tbGap);
            BindControl(tbGap, attrGap, "Distance", "Text");
            Reg(attrGap, tab, null, tbGap, chkGap, null);

            chkMat = MakeFilter(parent, attrMat, 238, y + 3);
            tbMat = new TextBox { Location = new Point(256, y), Size = new Size(72, 22), Text = defMat, Font = Font };
            parent.Controls.Add(tbMat);
            BindControl(tbMat, attrMat, "String", "Text");
            Reg(attrMat, tab, null, tbMat, chkMat, null);

            chkOn = MakeFilter(parent, attrOn, 336, y + 3);
            cbOn = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(354, y), Size = new Size(78, 22), Font = Font };
            cbOn.Items.AddRange(new object[] { T("No"), T("Yes") });
            cbOn.SelectedIndex = defOn;
            cbOn.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            parent.Controls.Add(cbOn);
            BindControl(cbOn, attrOn, "Integer", "SelectedIndex");
            Reg(attrOn, tab, null, cbOn, chkOn, null);

            chkCls = MakeFilter(parent, attrCls, 438, y + 3);
            tbCls = new TextBox { Location = new Point(456, y), Size = new Size(30, 22), Text = defCls, Font = Font };
            parent.Controls.Add(tbCls);
            BindControl(tbCls, attrCls, "String", "Text");
            Reg(attrCls, tab, null, tbCls, chkCls, null);

            chkName = MakeFilter(parent, attrName, 492, y + 3);
            tbName = new TextBox { Location = new Point(510, y), Size = new Size(80, 22), Text = defName, Font = Font };
            parent.Controls.Add(tbName);
            BindControl(tbName, attrName, "String", "Text");
            Reg(attrName, tab, null, tbName, chkName, null);

            chkPre = MakeFilter(parent, attrPre, 600, y + 3);
            tbPre = new TextBox { Location = new Point(618, y), Size = new Size(48, 22), Text = defPre, Font = Font };
            parent.Controls.Add(tbPre);
            BindControl(tbPre, attrPre, "String", "Text");
            Reg(attrPre, tab, null, tbPre, chkPre, null);

            chkNo = MakeFilter(parent, attrNo, 672, y + 3);
            tbNo = new TextBox { Location = new Point(690, y), Size = new Size(44, 22), Text = defNo, Font = Font };
            parent.Controls.Add(tbNo);
            BindControl(tbNo, attrNo, "Integer", "Text");
            Reg(attrNo, tab, null, tbNo, chkNo, null);
        }

        private void AddTransparentSchematic(TabPage t, PictureBox pb, string name, int x, int y, int w = 450, int h = 260, PictureBoxSizeMode mode = PictureBoxSizeMode.Normal)
        {
            pb.Name = name;
            pb.Location = new Point(x, y);
            pb.Size = new Size(w, h);
            pb.SizeMode = mode;
            pb.BackColor = Color.Transparent;
            pb.BorderStyle = BorderStyle.None;
            t.Controls.Add(pb);
        }

        // ============================================================
        // SEKME 1: GENEL GEOMETRI
        // ============================================================
        private void BuildGeometryTab()
        {
            _tabGeo = NewTab("TabGeo");

            GroupBox grpRef = AddLocalizedGroup(_tabGeo, "GrpLayoutRef", 8, 6, 478, 192);
            AddRowImgCombo(_tabGeo, grpRef, ref _cmbLayout, ref _chkLayout, "Layout", "Layout", 20, 146, 178, 288);
            _cmbLayout.AddItem(T("Layout0"), "layout_straight");
            _cmbLayout.AddItem(T("Layout1"), "layout_90_landing_right");
            _cmbLayout.AddItem(T("Layout2"), "layout_90_landing_left");
            _cmbLayout.AddItem(T("Layout3"), "layout_90_winder3_right");
            _cmbLayout.AddItem(T("Layout4"), "layout_90_winder3_left");
            _cmbLayout.AddItem(T("Layout5"), "layout_90_winder4_right");
            _cmbLayout.AddItem(T("Layout6"), "layout_90_winder4_left");
            _cmbLayout.AddItem(T("Layout7"), "layout_180_landing_right");
            _cmbLayout.AddItem(T("Layout8"), "layout_180_landing_left");
            _cmbLayout.AddItem(T("Layout9"), "layout_straight_landing");
            _cmbLayout.SelectedIndex = 0;
            _cmbLayout.SelectedIndexChanged += delegate { UpdateFieldStates(); UpdateSchematics(); };

            AddRowCombo(_tabGeo, grpRef, ref _cmbAnchorMode, ref _chkAnchorMode, "AnchorMode", "AnchorMode", 70, new[] { T("Anchor0"), T("Anchor1") }, 0, 210);
            AddRowCombo(_tabGeo, grpRef, ref _cmbUseCustomElev, ref _chkUseCustomElev, "UseCustomElev", "UseCustomElev", 98, new[] { T("ElevFromPts"), T("ElevManual") }, 0, 210);
            _cmbUseCustomElev.SelectedIndexChanged += delegate
            {
                if (_loading) return;
                if (_cmbUseCustomElev.SelectedIndex == 1)
                {
                    double pz1, pz2;
                    if (UserDefaultsStore.TryLoadPickedElevations(out pz1, out pz2) && pz2 > pz1)
                    {
                        _loading = true;
                        try
                        {
                            _txtStartElev.Text = pz1.ToString("0.##", CultureInfo.InvariantCulture);
                            _txtEndElev.Text = pz2.ToString("0.##", CultureInfo.InvariantCulture);
                        }
                        finally { _loading = false; }
                    }
                    CheckFilter("UseCustomElev");
                    CheckFilter("StartElev");
                    CheckFilter("EndElev");
                }
                UpdateFieldStates();
                UpdateRiserHint();
            };
            AddRowText(_tabGeo, grpRef, ref _txtStartElev, ref _chkStartElev, "StartElev", "StartElev", "Distance", 126, "0", 110);
            _txtStartElev.TextChanged += delegate { if (!_loading) UpdateRiserHint(); };
            AddRowText(_tabGeo, grpRef, ref _txtEndElev, ref _chkEndElev, "EndElev", "EndElev", "Distance", 154, "3000", 110);
            _txtEndElev.TextChanged += delegate { if (!_loading) UpdateRiserHint(); };

            GroupBox grpSteps = AddLocalizedGroup(_tabGeo, "GrpSteps", 8, 204, 478, 198);
            AddRowCombo(_tabGeo, grpSteps, ref _cmbAutoRiser, ref _chkAutoRiser, "AutoRiser", "AutoRiser", 22, new[] { T("RiserManual"), T("RiserAuto") }, 1, 210);
            _cmbAutoRiser.SelectedIndexChanged += delegate { UpdateFieldStates(); UpdateRiserHint(); };

            AddRowText(_tabGeo, grpSteps, ref _txtRiserCount, ref _chkRiserCount, "RiserCount", "RiserCount", "Integer", 50, "11", 60);
            _txtRiserCount.TextChanged += delegate { if (!_loading) UpdateRiserHint(); };
            _btnApplyRecRiser = new Button { Text = T("BtnRecommend"), Location = new Point(274, 49), Size = new Size(52, 24), Font = Font };
            _btnApplyRecRiser.Click += OnRecommendRiserClick;
            grpSteps.Controls.Add(_btnApplyRecRiser);
            _lblRiserHint = new Label { Location = new Point(332, 54), Size = new Size(140, 18), ForeColor = Color.FromArgb(11, 114, 133), Font = new Font("Segoe UI", 8.0f, FontStyle.Bold) };
            grpSteps.Controls.Add(_lblRiserHint);

            AddRowText(_tabGeo, grpSteps, ref _txtStairWidth, ref _chkStairWidth, "StairWidth", "StairWidth", "Distance", 78, "1000", 110);
            AddRowText(_tabGeo, grpSteps, ref _txtGoing, ref _chkGoing, "Going", "Going", "Distance", 106, "280", 110);
            _txtGoing.TextChanged += delegate { if (!_loading) UpdateRiserHint(); };
            AddRowCombo(_tabGeo, grpSteps, ref _cmbAutoGoing, ref _chkAutoGoing, "AutoGoing", "AutoGoing", 134, new[] { T("No"), T("Yes") }, 0, 110);
            _cmbAutoGoing.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddRowCombo(_tabGeo, grpSteps, ref _cmbTopTread, ref _chkTopTread, "TopTread", "TopTread", 162, new[] { T("No"), T("Yes") }, 0, 110);

            GroupBox grpTurn = AddLocalizedGroup(_tabGeo, "GrpTurnDims", 8, 408, 478, 112);
            AddRowText(_tabGeo, grpTurn, ref _txtFirstFlight, ref _chkFirstFlight, "FirstFlight", "FirstFlight", "Integer", 22, "5", 110);
            AddRowText(_tabGeo, grpTurn, ref _txtLandingLength, ref _chkLandingLength, "LandingLength", "LandingLength", "Distance", 50, "1000", 110);
            AddRowText(_tabGeo, grpTurn, ref _txtFlightGap, ref _chkFlightGap, "FlightGap", "FlightGap", "Distance", 78, "0", 110);

            AddTransparentSchematic(_tabGeo, _picGeo, "picGeo", 498, 30);

            GroupBox grpSum = AddLocalizedGroup(_tabGeo, "GrpSummary", 496, 326, 452, 94);
            _lblSummaryLine1 = new Label { Location = new Point(12, 26), Size = new Size(428, 22), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = Color.FromArgb(16, 42, 67) };
            _lblSummaryLine2 = new Label { Location = new Point(12, 54), Size = new Size(428, 24), Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), ForeColor = Color.FromArgb(11, 114, 133) };
            grpSum.Controls.Add(_lblSummaryLine1);
            grpSum.Controls.Add(_lblSummaryLine2);

            GroupBox grpFirst = AddLocalizedGroup(_tabGeo, "GrpFirstRiser", 496, 426, 452, 94);
            AddRowText(_tabGeo, grpFirst, ref _txtFirstRiserAdd, ref _chkFirstRiserAdd, "FirstRiserAdd", "FirstRiserAdd", "Distance", 20, "0", 80);
            _txtFirstRiserAdd.TextChanged += delegate { if (!_loading) UpdateRiserHint(); };
            _lblFirstRiser = new Label { Location = new Point(300, 24), Size = new Size(146, 19), ForeColor = Color.FromArgb(11, 114, 133), Font = new Font("Segoe UI", 8.0f, FontStyle.Bold) };
            grpFirst.Controls.Add(_lblFirstRiser);
            Label lblFirst = AddLocalizedLabel(grpFirst, "FirstRiserHint", 12, 48, 430, 42, new Font("Segoe UI", 8.0f));
            lblFirst.ForeColor = SystemColors.GrayText;
        }

        // ============================================================
        // SEKME 2: LIMON KIRISLERI
        // ============================================================
        private void BuildStringerTab()
        {
            _tabStr = NewTab("TabStringer");

            AddRowImgCombo(_tabStr, _tabStr, ref _cmbStringer, ref _chkStringer, "StringerType", "StringerType", 8, 174, 208, 300);
            _cmbStringer.AddItem(T("Str0"), "stringer_monocoque");
            _cmbStringer.AddItem(T("Str1"), "stringer_dualcoque");
            _cmbStringer.AddItem(T("Str2"), "stringer_plate_straight");
            _cmbStringer.AddItem(T("Str3"), "stringer_plate_sawtooth");
            _cmbStringer.SelectedIndex = 1;
            _cmbStringer.SelectedIndexChanged += delegate { UpdateFieldStates(); UpdateSchematics(); };

            AddPartTableHeaders(_tabStr, 60);
            AddFullPartRow(_tabStr, _tabStr, 78, "RowStringer",
                ref _txtStringerProfile, ref _chkStringerProfile, "StringerProfile", "P200*100*2",
                ref _txtStringerMaterial, ref _chkStringerMaterial, "StringerMaterial", "S235JR",
                ref _cmbStringerRot, ref _chkStringerRot, "StringerRot",
                ref _txtStringerClass, ref _chkStringerClass, "StringerClass", "11",
                ref _txtStringerName, ref _chkStringerName, "StringerName", "ŞASİ",
                ref _txtStrPartPre, ref _chkStrPartPre, "StrPartPre", "PLK",
                ref _txtStrPartNo, ref _chkStrPartNo, "StrPartNo", "1",
                true,
                ref _txtStrAsmPre, ref _chkStrAsmPre, "StrAsmPre", "MR",
                ref _txtStrAsmNo, ref _chkStrAsmNo, "StrAsmNo", "1");

            TextBox d1 = null, d2 = null;
            CheckBox dc1 = null, dc2 = null;
            AddFullPartRow(_tabStr, _tabStr, 108, "RowPedestal",
                ref _txtPedestalProfile, ref _chkPedestalProfile, "PedestalProfile", "P200*100*2",
                ref _txtPedestalMaterial, ref _chkPedestalMaterial, "PedestalMaterial", "S235JR",
                ref _cmbPedestalRot, ref _chkPedestalRot, "PedestalRot",
                ref _txtPedestalClass, ref _chkPedestalClass, "PedestalClass", "5",
                ref _txtPedestalName, ref _chkPedestalName, "PedestalName", "AYAK",
                ref _txtPedPartPre, ref _chkPedPartPre, "PedPartPre", "A",
                ref _txtPedPartNo, ref _chkPedPartNo, "PedPartNo", "1",
                false,
                ref d1, ref dc1, null, null,
                ref d2, ref dc2, null, null);

            GroupBox grpProf = AddLocalizedGroup(_tabStr, "GrpProfStringer", 8, 144, 474, 224);
            AddRowCombo(_tabStr, grpProf, ref _cmbStrJoint, ref _chkStrJoint, "StrJoint", "StrJoint", 22, new[] { T("StrJoint0"), T("StrJoint1") }, 1, 226);
            AddRowText(_tabStr, grpProf, ref _txtEdgeOffset, ref _chkEdgeOffset, "EdgeOffset", "EdgeOffset", "Distance", 50, "0", 110);
            AddRowCombo(_tabStr, grpProf, ref _cmbSupportType, ref _chkSupportType, "SupportType", "SupportType", 78, new[] { T("Sup0"), T("Sup1") }, 1, 226);
            _cmbSupportType.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddRowText(_tabStr, grpProf, ref _txtSeatPlateThk, ref _chkSeatPlateThk, "SeatPlateThk", "SeatPlateThk", "Distance", 106, "10", 110);
            AddRowText(_tabStr, grpProf, ref _txtSeatPlateChm, ref _chkSeatPlateChm, "SeatPlateChm", "SeatPlateChm", "Distance", 134, "20", 110);
            AddRowText(_tabStr, grpProf, ref _txtSeatPlateGap, ref _chkSeatPlateGap, "SeatPlateGap", "SeatPlateGap", "Distance", 162, "2", 110);
            AddRowText(_tabStr, grpProf, ref _txtSupportZGap, ref _chkSupportZGap, "SupportZGap", "SupportZGap", "Distance", 190, "0", 110);

            GroupBox grpPl = AddLocalizedGroup(_tabStr, "GrpPlateSection", 8, 374, 474, 146);
            AddRowText(_tabStr, grpPl, ref _txtPlateThickness, ref _chkPlateThickness, "PlateThickness", "PlateThickness", "Distance", 22, "10", 110);
            AddRowText(_tabStr, grpPl, ref _txtPlateWidth, ref _chkPlateWidth, "PlateWidth", "PlateWidth", "Distance", 50, "280", 110);
            AddRowText(_tabStr, grpPl, ref _txtPlateTopProj, ref _chkPlateTopProj, "PlateTopProj", "PlateTopProj", "Distance", 78, "45", 110);
            AddRowText(_tabStr, grpPl, ref _txtPlateWaist, ref _chkPlateWaist, "PlateWaist", "PlateWaist", "Distance", 106, "80", 110);

            AddTransparentSchematic(_tabStr, _picStr, "picStr", 494, 186);
        }

        // ============================================================
        // SEKME 3: UC DETAYLARI & KOLONLAR
        // ============================================================
        private void BuildEndsAndColumnsTab()
        {
            _tabEndsCols = NewTab("TabEndsCols");

            GroupBox grpEnds = AddLocalizedGroup(_tabEndsCols, "GrpPlateEnds", 8, 6, 476, 286);
            AddRowImgCombo(_tabEndsCols, grpEnds, ref _cmbPlStartSty, ref _chkPlStartSty, "PlStartSty", "PlStartSty", 20, 140, 174, 290);
            _cmbPlStartSty.AddItem(T("PlStart0"), "pl_start_floor");
            _cmbPlStartSty.AddItem(T("PlStart1"), "pl_start_square");
            _cmbPlStartSty.AddItem(T("PlStart2"), "pl_start_foot");
            _cmbPlStartSty.AddItem(T("PlStart3"), "pl_start_apron");
            _cmbPlStartSty.AddItem(T("PlStart4"), "pl_start_bevel");
            _cmbPlStartSty.AddItem(T("PlStart5"), "pl_start_notch");
            _cmbPlStartSty.SelectedIndex = 0;
            _cmbPlStartSty.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddRowText(_tabEndsCols, grpEnds, ref _txtPlStartExt, ref _chkPlStartExt, "PlStartExt", "PlStartExt", "Distance", 70, "150", 110);
            AddRowText(_tabEndsCols, grpEnds, ref _txtPlStartZOff, ref _chkPlStartZOff, "PlStartZOff", "PlStartZOff", "Distance", 98, "0", 110);

            AddRowImgCombo(_tabEndsCols, grpEnds, ref _cmbPlEndSty, ref _chkPlEndSty, "PlEndSty", "PlEndSty", 128, 140, 174, 290);
            _cmbPlEndSty.AddItem(T("PlEnd0"), "pl_end_plumb");
            _cmbPlEndSty.AddItem(T("PlEnd1"), "pl_end_square");
            _cmbPlEndSty.AddItem(T("PlEnd2"), "pl_end_stub");
            _cmbPlEndSty.AddItem(T("PlEnd3"), "pl_end_notch");
            _cmbPlEndSty.AddItem(T("PlEnd4"), "pl_end_droptab");
            _cmbPlEndSty.AddItem(T("PlEnd5"), "pl_end_flush");
            _cmbPlEndSty.SelectedIndex = 0;
            _cmbPlEndSty.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddRowText(_tabEndsCols, grpEnds, ref _txtPlEndExt, ref _chkPlEndExt, "PlEndExt", "PlEndExt", "Distance", 178, "150", 110);
            AddRowText(_tabEndsCols, grpEnds, ref _txtPlNotchH, ref _chkPlNotchH, "PlNotchH", "PlNotchH", "Distance", 206, "120", 110);
            AddRowText(_tabEndsCols, grpEnds, ref _txtPlEndZOff, ref _chkPlEndZOff, "PlEndZOff", "PlEndZOff", "Distance", 234, "0", 110);

            AddTransparentSchematic(_tabEndsCols, _picEndsCols, "picEndsCols", 496, 24);

            GroupBox grpCol = AddLocalizedGroup(_tabEndsCols, "GrpColumns", 8, 304, 940, 168);
            AddInlineCombo(_tabEndsCols, grpCol, ref _cmbColMode, ref _chkColMode, "ColMode", "ColMode", 10, 24, 134, 210, new[] { T("ColMode0"), T("ColMode1"), T("ColMode2"), T("ColMode3") }, 0);
            _cmbColMode.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddInlineText(_tabEndsCols, grpCol, ref _txtColBaseOff, ref _chkColBaseOff, "ColBaseOff", "ColBaseOff", "Distance", 400, 24, 152, 92, "0");

            AddPartTableHeaders(grpCol, 64);
            AddFullPartRow(_tabEndsCols, grpCol, 84, "RowColumn",
                ref _txtColProf, ref _chkColProf, "ColProf", "P100*100*4",
                ref _txtColMat, ref _chkColMat, "ColMat", "S235JR",
                ref _cmbColRot, ref _chkColRot, "ColRot",
                ref _txtColCls, ref _chkColCls, "ColCls", "4",
                ref _txtColName, ref _chkColName, "ColName", "KOLON",
                ref _txtColPartPre, ref _chkColPartPre, "ColPartPre", "KL",
                ref _txtColPartNo, ref _chkColPartNo, "ColPartNo", "1",
                true,
                ref _txtColAsmPre, ref _chkColAsmPre, "ColAsmPre", "KLN",
                ref _txtColAsmNo, ref _chkColAsmNo, "ColAsmNo", "1");
        }

        // ============================================================
        // SEKME 4: PLAKALAR & CIVATALAR
        // ============================================================
        private void BuildPlatesAndBoltsTab()
        {
            _tabPlatesBolts = NewTab("TabPlatesBolts");

            // Ust grup: Plaka & Kosebent eleman ozellikleri (Ebat/Profil | Malzeme | Sinif | Ad | Parca Pozu)
            GroupBox grpParts = AddLocalizedGroup(_tabPlatesBolts, "GrpConnParts", 8, 6, 940, 134);
            var hdrFont = new Font("Segoe UI", 8.1f, FontStyle.Bold);
            AddLocalizedLabel(grpParts, "ColElement", 8, 20, 74, 16, hdrFont);
            AddLocalizedLabel(grpParts, "ColSizeDim", 86, 20, 224, 16, hdrFont);
            AddLocalizedLabel(grpParts, "ColMaterial", 322, 20, 92, 16, hdrFont);
            AddLocalizedLabel(grpParts, "ColClass", 430, 20, 52, 16, hdrFont);
            AddLocalizedLabel(grpParts, "ColName", 494, 20, 112, 16, hdrFont);
            AddLocalizedLabel(grpParts, "ColPartPos", 624, 20, 160, 16, hdrFont);

            // Satir 1: Limon Taban / Alin Plakasi (t x W x L)
            AddPlatePartRow(_tabPlatesBolts, grpParts, 38, "RowStrBp",
                ref _txtBasePltThk, ref _chkBasePltThk, "BasePltThk", "12",
                ref _txtBasePltW, ref _chkBasePltW, "BasePltW", "200",
                ref _txtBasePltL, ref _chkBasePltL, "BasePltL", "250",
                ref _txtBpMat, ref _chkBpMat, "BpMat", "S235JR",
                ref _txtBpCls, ref _chkBpCls, "BpCls", "3",
                ref _txtBpName, ref _chkBpName, "BpName", "TABAN_PL",
                ref _txtBpPre, ref _chkBpPre, "BpPre", "TP",
                ref _txtBpNo, ref _chkBpNo, "BpNo", "1");

            // Satir 2: Kolon Ayagina Ozel Taban Plakasi (t x W x L)
            AddPlatePartRow(_tabPlatesBolts, grpParts, 68, "RowColBp",
                ref _txtColBpThk, ref _chkColBpThk, "ColBpThk", "15",
                ref _txtColBpW, ref _chkColBpW, "ColBpW", "220",
                ref _txtColBpL, ref _chkColBpL, "ColBpL", "220",
                ref _txtColBpMat, ref _chkColBpMat, "ColBpMat", "S235JR",
                ref _txtColBpCls, ref _chkColBpCls, "ColBpCls", "3",
                ref _txtColBpName, ref _chkColBpName, "ColBpName", "KOLON_TP",
                ref _txtColBpPre, ref _chkColBpPre, "ColBpPre", "KTP",
                ref _txtColBpNo, ref _chkColBpNo, "ColBpNo", "1");

            // Satir 3: Kosebent (L-Profil + "..." ProfileCatalog)
            AddAnglePartRow(_tabPlatesBolts, grpParts, 98, "RowAngle",
                ref _txtAngProf, ref _chkAngProf, "AngProf", "L80*80*8",
                ref _txtAngMat, ref _chkAngMat, "AngMat", "S235JR",
                ref _txtAngCls, ref _chkAngCls, "AngCls", "6",
                ref _txtAngName, ref _chkAngName, "AngName", "KOSEBENT",
                ref _txtAngPre, ref _chkAngPre, "AngPre", "KS",
                ref _txtAngNo, ref _chkAngNo, "AngNo", "1");

            // Sol alt 1: Baglanti Yerlesimi
            GroupBox grpPlace = AddLocalizedGroup(_tabPlatesBolts, "GrpConnPlacement", 8, 146, 474, 142);
            AddRowCombo(_tabPlatesBolts, grpPlace, ref _cmbBasePltOn, ref _chkBasePltOn, "BasePltOn", "BasePltOn", 22, new[] { T("BotConn0"), T("BotConn1"), T("BotConn2"), T("BotConn3") }, 0, 224);
            _cmbBasePltOn.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddRowCombo(_tabPlatesBolts, grpPlace, ref _cmbStrTopConn, ref _chkStrTopConn, "StrTopConn", "StrTopConn", 50, new[] { T("TopConn0"), T("TopConn1"), T("TopConn2"), T("TopConn3") }, 0, 224);
            _cmbStrTopConn.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddRowCombo(_tabPlatesBolts, grpPlace, ref _cmbColBpOn, ref _chkColBpOn, "ColBpOn", "ColBpOn", 78, new[] { T("No"), T("Yes") }, 0, 110);
            _cmbColBpOn.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddRowText(_tabPlatesBolts, grpPlace, ref _txtAngLen, ref _chkAngLen, "AngLen", "AngLen", "Distance", 106, "200", 110);

            // Sol alt 2: Civata, Delik & Delik Iptali
            GroupBox grpBolts = AddLocalizedGroup(_tabPlatesBolts, "GrpBolts", 8, 294, 474, 226);
            AddRowCombo(_tabPlatesBolts, grpBolts, ref _cmbBoltMode, ref _chkBoltMode, "BoltMode", "BoltMode", 22, new[] { T("BoltMode0"), T("BoltMode1"), T("BoltMode2") }, 1, 200);
            _cmbBoltMode.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddInlineText(_tabPlatesBolts, grpBolts, ref _txtBoltStd, ref _chkBoltStd, "BoltStd", "BoltStd", "String", 10, 56, 36, 86, "8.8XOX");
            AddInlineText(_tabPlatesBolts, grpBolts, ref _txtBoltDia, ref _chkBoltDia, "BoltDia", "BoltDia", "Distance", 162, 56, 48, 56, "16");
            AddInlineText(_tabPlatesBolts, grpBolts, ref _txtBoltTol, ref _chkBoltTol, "BoltTol", "BoltTol", "Distance", 300, 56, 34, 52, "2");

            AddInlineText(_tabPlatesBolts, grpBolts, ref _txtBoltDistX, ref _chkBoltDistX, "BoltDistX", "BoltDistX", "String", 10, 90, 44, 78, "140");
            AddInlineText(_tabPlatesBolts, grpBolts, ref _txtBoltDistY, ref _chkBoltDistY, "BoltDistY", "BoltDistY", "String", 162, 90, 18, 78, "120");
            AddInlineText(_tabPlatesBolts, grpBolts, ref _txtBoltDel, ref _chkBoltDel, "BoltDel", "BoltDel", "String", 290, 90, 46, 110, "");

            AddInlineText(_tabPlatesBolts, grpBolts, ref _txtColBoltX, ref _chkColBoltX, "ColBoltX", "ColBoltX", "String", 10, 124, 44, 78, "140");
            AddInlineText(_tabPlatesBolts, grpBolts, ref _txtColBoltY, ref _chkColBoltY, "ColBoltY", "ColBoltY", "String", 162, 124, 18, 78, "140");
            AddInlineText(_tabPlatesBolts, grpBolts, ref _txtColBoltDel, ref _chkColBoltDel, "ColBoltDel", "ColBoltDel", "String", 290, 124, 46, 110, "");

            Label lblDelHint = AddLocalizedLabel(grpBolts, "BoltDelHint", 12, 162, 448, 46, new Font("Segoe UI", 8.2f, FontStyle.Italic));
            lblDelHint.ForeColor = SystemColors.GrayText;

            AddTransparentSchematic(_tabPlatesBolts, _picPlatesBolts, "picPlatesBolts", 494, 194);
        }

        private void AddPlatePartRow(
            TabPage tab, Control parent, int y, string rowKey,
            ref TextBox tbThk, ref CheckBox chkThk, string attrThk, string defThk,
            ref TextBox tbW, ref CheckBox chkW, string attrW, string defW,
            ref TextBox tbL, ref CheckBox chkL, string attrL, string defL,
            ref TextBox tbMat, ref CheckBox chkMat, string attrMat, string defMat,
            ref TextBox tbCls, ref CheckBox chkCls, string attrCls, string defCls,
            ref TextBox tbName, ref CheckBox chkName, string attrName, string defName,
            ref TextBox tbPre, ref CheckBox chkPre, string attrPre, string defPre,
            ref TextBox tbNo, ref CheckBox chkNo, string attrNo, string defNo)
        {
            Label lbl = AddLocalizedLabel(parent, rowKey, 8, y + 4, 74, 18, Font);

            chkThk = MakeFilter(parent, attrThk, 86, y + 3);
            tbThk = new TextBox { Location = new Point(104, y), Size = new Size(40, 22), Text = defThk, Font = Font };
            parent.Controls.Add(tbThk);
            BindControl(tbThk, attrThk, "Distance", "Text");
            Reg(attrThk, tab, lbl, tbThk, chkThk, null);

            parent.Controls.Add(new Label { Text = "×", Location = new Point(146, y + 3), Size = new Size(12, 18), Font = Font, TextAlign = ContentAlignment.MiddleCenter });

            chkW = MakeFilter(parent, attrW, 160, y + 3);
            tbW = new TextBox { Location = new Point(178, y), Size = new Size(46, 22), Text = defW, Font = Font };
            parent.Controls.Add(tbW);
            BindControl(tbW, attrW, "Distance", "Text");
            Reg(attrW, tab, null, tbW, chkW, null);

            parent.Controls.Add(new Label { Text = "×", Location = new Point(226, y + 3), Size = new Size(12, 18), Font = Font, TextAlign = ContentAlignment.MiddleCenter });

            chkL = MakeFilter(parent, attrL, 240, y + 3);
            tbL = new TextBox { Location = new Point(258, y), Size = new Size(48, 22), Text = defL, Font = Font };
            parent.Controls.Add(tbL);
            BindControl(tbL, attrL, "Distance", "Text");
            Reg(attrL, tab, null, tbL, chkL, null);

            chkMat = MakeFilter(parent, attrMat, 322, y + 3);
            tbMat = new TextBox { Location = new Point(340, y), Size = new Size(76, 22), Text = defMat, Font = Font };
            parent.Controls.Add(tbMat);
            BindControl(tbMat, attrMat, "String", "Text");
            Reg(attrMat, tab, null, tbMat, chkMat, null);

            chkCls = MakeFilter(parent, attrCls, 430, y + 3);
            tbCls = new TextBox { Location = new Point(448, y), Size = new Size(34, 22), Text = defCls, Font = Font };
            parent.Controls.Add(tbCls);
            BindControl(tbCls, attrCls, "String", "Text");
            Reg(attrCls, tab, null, tbCls, chkCls, null);

            chkName = MakeFilter(parent, attrName, 494, y + 3);
            tbName = new TextBox { Location = new Point(512, y), Size = new Size(96, 22), Text = defName, Font = Font };
            parent.Controls.Add(tbName);
            BindControl(tbName, attrName, "String", "Text");
            Reg(attrName, tab, null, tbName, chkName, null);

            chkPre = MakeFilter(parent, attrPre, 624, y + 3);
            tbPre = new TextBox { Location = new Point(642, y), Size = new Size(54, 22), Text = defPre, Font = Font };
            parent.Controls.Add(tbPre);
            BindControl(tbPre, attrPre, "String", "Text");
            Reg(attrPre, tab, null, tbPre, chkPre, null);

            chkNo = MakeFilter(parent, attrNo, 704, y + 3);
            tbNo = new TextBox { Location = new Point(722, y), Size = new Size(46, 22), Text = defNo, Font = Font };
            parent.Controls.Add(tbNo);
            BindControl(tbNo, attrNo, "Integer", "Text");
            Reg(attrNo, tab, null, tbNo, chkNo, null);
        }

        private void AddAnglePartRow(
            TabPage tab, Control parent, int y, string rowKey,
            ref TextBox tbProf, ref CheckBox chkProf, string attrProf, string defProf,
            ref TextBox tbMat, ref CheckBox chkMat, string attrMat, string defMat,
            ref TextBox tbCls, ref CheckBox chkCls, string attrCls, string defCls,
            ref TextBox tbName, ref CheckBox chkName, string attrName, string defName,
            ref TextBox tbPre, ref CheckBox chkPre, string attrPre, string defPre,
            ref TextBox tbNo, ref CheckBox chkNo, string attrNo, string defNo)
        {
            Label lbl = AddLocalizedLabel(parent, rowKey, 8, y + 4, 74, 18, Font);

            chkProf = MakeFilter(parent, attrProf, 86, y + 3);
            tbProf = new TextBox { Location = new Point(104, y), Size = new Size(168, 22), Text = defProf, Font = Font };
            parent.Controls.Add(tbProf);
            BindControl(tbProf, attrProf, "String", "Text");
            TextBox profBox = tbProf;
            var pCat = new ProfileCatalog { Name = attrProf + "Cat", Location = new Point(276, y - 1), Size = new Size(28, 23) };
#if !TEKLA_19
            pCat.ButtonText = "...";
#endif
            pCat.SelectClicked += delegate { pCat.SelectedProfile = profBox.Text; };
            pCat.SelectionDone += delegate { profBox.Text = pCat.SelectedProfile; };
            parent.Controls.Add(pCat);
            Reg(attrProf, tab, lbl, tbProf, chkProf, pCat);

            chkMat = MakeFilter(parent, attrMat, 322, y + 3);
            tbMat = new TextBox { Location = new Point(340, y), Size = new Size(76, 22), Text = defMat, Font = Font };
            parent.Controls.Add(tbMat);
            BindControl(tbMat, attrMat, "String", "Text");
            Reg(attrMat, tab, null, tbMat, chkMat, null);

            chkCls = MakeFilter(parent, attrCls, 430, y + 3);
            tbCls = new TextBox { Location = new Point(448, y), Size = new Size(34, 22), Text = defCls, Font = Font };
            parent.Controls.Add(tbCls);
            BindControl(tbCls, attrCls, "String", "Text");
            Reg(attrCls, tab, null, tbCls, chkCls, null);

            chkName = MakeFilter(parent, attrName, 494, y + 3);
            tbName = new TextBox { Location = new Point(512, y), Size = new Size(96, 22), Text = defName, Font = Font };
            parent.Controls.Add(tbName);
            BindControl(tbName, attrName, "String", "Text");
            Reg(attrName, tab, null, tbName, chkName, null);

            chkPre = MakeFilter(parent, attrPre, 624, y + 3);
            tbPre = new TextBox { Location = new Point(642, y), Size = new Size(54, 22), Text = defPre, Font = Font };
            parent.Controls.Add(tbPre);
            BindControl(tbPre, attrPre, "String", "Text");
            Reg(attrPre, tab, null, tbPre, chkPre, null);

            chkNo = MakeFilter(parent, attrNo, 704, y + 3);
            tbNo = new TextBox { Location = new Point(722, y), Size = new Size(46, 22), Text = defNo, Font = Font };
            parent.Controls.Add(tbNo);
            BindControl(tbNo, attrNo, "Integer", "Text");
            Reg(attrNo, tab, null, tbNo, chkNo, null);
        }

        // ============================================================
        // SEKME 4: BASAMAKLAR
        // ============================================================
        private void BuildTreadTab()
        {
            _tabTrd = NewTab("TabTreads");

            AddRowImgCombo(_tabTrd, _tabTrd, ref _cmbTread, ref _chkTread, "TreadType", "TreadType", 8, 174, 208, 300);
            _cmbTread.AddItem(T("Trd0"), "tread_framed");
            _cmbTread.AddItem(T("Trd1"), "tread_ubent");
            _cmbTread.SelectedIndex = 0;
            _cmbTread.SelectedIndexChanged += delegate { UpdateFieldStates(); UpdateSchematics(); };
            AddInlineCombo(_tabTrd, _tabTrd, ref _cmbTrdAsmMode, ref _chkTrdAsmMode, "TrdAsmMode", "TrdAsmMode", 522, 18, 128, 270, new[] { T("TrdAsm0"), T("TrdAsm1"), T("TrdAsm2") }, 0);

            AddPartTableHeaders(_tabTrd, 60);
            AddFullPartRow(_tabTrd, _tabTrd, 78, "RowFrame",
                ref _txtTreadProfile, ref _chkTreadProfile, "TreadProfile", "P40*40*2",
                ref _txtTreadMaterial, ref _chkTreadMaterial, "TreadMaterial", "S235JR",
                ref _cmbTreadRot, ref _chkTreadRot, "TreadRot",
                ref _txtTreadClass, ref _chkTreadClass, "TreadClass", "86",
                ref _txtTreadName, ref _chkTreadName, "TreadName", "BASAMAK",
                ref _txtTrdPartPre, ref _chkTrdPartPre, "TrdPartPre", "PLK",
                ref _txtTrdPartNo, ref _chkTrdPartNo, "TrdPartNo", "1",
                true,
                ref _txtTrdAsmPre, ref _chkTrdAsmPre, "TrdAsmPre", "HOP",
                ref _txtTrdAsmNo, ref _chkTrdAsmNo, "TrdAsmNo", "1");

            TextBox d1 = null, d2 = null;
            CheckBox dc1 = null, dc2 = null;
            AddFullPartRow(_tabTrd, _tabTrd, 108, "RowStiff",
                ref _txtStiffProfile, ref _chkStiffProfile, "StiffProfile", "P40*40*2",
                ref _txtStiffMaterial, ref _chkStiffMaterial, "StiffMaterial", "S235JR",
                ref _cmbStiffRot, ref _chkStiffRot, "StiffRot",
                ref _txtStiffClass, ref _chkStiffClass, "StiffClass", "86",
                ref _txtStiffName, ref _chkStiffName, "StiffName", "KAYIT",
                ref _txtStfPartPre, ref _chkStfPartPre, "StfPartPre", "K",
                ref _txtStfPartNo, ref _chkStfPartNo, "StfPartNo", "1",
                false,
                ref d1, ref dc1, null, null,
                ref d2, ref dc2, null, null);

            AddCoverPlateRow(_tabTrd, _tabTrd, 138,
                ref _txtTreadCoverThk, ref _chkTreadCoverThk, "TreadCoverThk", "2",
                ref _txtTreadCoverGap, ref _chkTreadCoverGap, "TreadCoverGap", "5",
                ref _txtTCovMat, ref _chkTCovMat, "TCovMat", "S235JR",
                ref _cmbTreadCoverOn, ref _chkTreadCoverOn, "TreadCoverOn", 0,
                ref _txtTCovCls, ref _chkTCovCls, "TCovCls", "86",
                ref _txtTCovName, ref _chkTCovName, "TCovName", "BASAMAK_SAC",
                ref _txtTCovPre, ref _chkTCovPre, "TCovPre", "PLK",
                ref _txtTCovNo, ref _chkTCovNo, "TCovNo", "1");

            GroupBox grpFramed = AddLocalizedGroup(_tabTrd, "GrpFramedTread", 8, 174, 474, 174);
            AddRowCombo(_tabTrd, grpFramed, ref _cmbTreadCorner, ref _chkTreadCorner, "CornerJoint", "TreadCorner", 22, new[] { T("Corner0"), T("Corner1") }, 1, 195);
            AddRowCombo(_tabTrd, grpFramed, ref _cmbWinderStiffDir, ref _chkWinderStiffDir, "WinderStiffDir", "WinderStiffDir", 50, new[] { T("StiffDir0"), T("StiffDir1"), T("StiffDir2") }, 0, 195);
            AddRowText(_tabTrd, grpFramed, ref _txtStiffCount, ref _chkStiffCount, "StiffCount", "StiffCount", "Integer", 78, "2", 110);
            AddRowText(_tabTrd, grpFramed, ref _txtTreadNosing, ref _chkTreadNosing, "TreadNosing", "TreadNosing", "Distance", 106, "0", 110);
            AddRowText(_tabTrd, grpFramed, ref _txtTrdSideGap, ref _chkTrdSideGap, "TrdSideGap", "TrdSideGap", "Distance", 134, "0", 110);

            GroupBox grpFolded = AddLocalizedGroup(_tabTrd, "GrpFoldedTread", 8, 356, 474, 118);
            AddRowText(_tabTrd, grpFolded, ref _txtUBentThick, ref _chkUBentThick, "UBentThick", "UBentThick", "Distance", 22, "10", 110);
            AddRowText(_tabTrd, grpFolded, ref _txtUBentFront, ref _chkUBentFront, "UBentFront", "UBentFront", "Distance", 50, "40", 110);
            AddRowText(_tabTrd, grpFolded, ref _txtUBentBack, ref _chkUBentBack, "UBentBack", "UBentBack", "Distance", 78, "40", 110);

            AddTransparentSchematic(_tabTrd, _picTrd, "picTrd", 494, 194);
        }

        // ============================================================
        // SEKME 5: ARA SAHANLIK
        // ============================================================
        private void BuildMidLandingTab()
        {
            _tabMidLand = NewTab("TabMidLand");
            TextBox d1 = null, d2 = null;
            CheckBox dc1 = null, dc2 = null;

            GroupBox grpMem = AddLocalizedGroup(_tabMidLand, "GrpMidLandMembers", 8, 8, 940, 140);
            AddPartTableHeaders(grpMem, 22);
            AddFullPartRow(_tabMidLand, grpMem, 40, "RowLandFrame",
                ref _txtLandProfile, ref _chkLandProfile, "LandProfile", "PL10*180",
                ref _txtLandMaterial, ref _chkLandMaterial, "LandMaterial", "S235JR",
                ref _cmbLandRot, ref _chkLandRot, "LandRot",
                ref _txtLandClass, ref _chkLandClass, "LandClass", "95",
                ref _txtLandName, ref _chkLandName, "LandName", "SAHANLIK",
                ref _txtLndPartPre, ref _chkLndPartPre, "LndPartPre", "P",
                ref _txtLndPartNo, ref _chkLndPartNo, "LndPartNo", "1",
                true,
                ref _txtLndAsmPre, ref _chkLndAsmPre, "LndAsmPre", "HOP",
                ref _txtLndAsmNo, ref _chkLndAsmNo, "LndAsmNo", "1");

            AddFullPartRow(_tabMidLand, grpMem, 70, "RowLandStiff",
                ref _txtLStfProfile, ref _chkLStfProfile, "LStfProfile", "P40*40*2",
                ref _txtLStfMaterial, ref _chkLStfMaterial, "LStfMaterial", "S235JR",
                ref _cmbLStfRot, ref _chkLStfRot, "LStfRot",
                ref _txtLStfClass, ref _chkLStfClass, "LStfClass", "95",
                ref _txtLStfName, ref _chkLStfName, "LStfName", "SH_KAYIT",
                ref _txtLStfPartPre, ref _chkLStfPartPre, "LStfPartPre", "P",
                ref _txtLStfPartNo, ref _chkLStfPartNo, "LStfPartNo", "1",
                false,
                ref d1, ref dc1, null, null,
                ref d2, ref dc2, null, null);

            AddCoverPlateRow(_tabMidLand, grpMem, 100,
                ref _txtLandPlateThk, ref _chkLandPlateThk, "LandPlateThk", "6",
                ref _txtLandPlateGap, ref _chkLandPlateGap, "LandPlateGap", "0",
                ref _txtLPltMat, ref _chkLPltMat, "LPltMat", "S235JR",
                ref _cmbLandPlateOn, ref _chkLandPlateOn, "LandPlateOn", 0,
                ref _txtLPltCls, ref _chkLPltCls, "LPltCls", "95",
                ref _txtLPltName, ref _chkLPltName, "LPltName", "SAHANLIK_SAC",
                ref _txtLPltPre, ref _chkLPltPre, "LPltPre", "PLK",
                ref _txtLPltNo, ref _chkLPltNo, "LPltNo", "1");

            GroupBox grpDet = AddLocalizedGroup(_tabMidLand, "GrpMidLandDetails", 8, 158, 474, 166);
            AddRowCombo(_tabMidLand, grpDet, ref _cmbLandCorner, ref _chkLandCorner, "LandCorner", "LandCorner", 24, new[] { T("Corner0"), T("Corner1") }, 1, 195);
            AddRowText(_tabMidLand, grpDet, ref _txtLStfCount, ref _chkLStfCount, "LStfCount", "LStfCount", "Integer", 54, "3", 110);
            AddRowCombo(_tabMidLand, grpDet, ref _cmbLStfDir, ref _chkLStfDir, "LStfDir", "LStfDir", 84, new[] { T("StiffDir0"), T("StiffDir1") }, 1, 195);

            Label lblNote = AddLocalizedLabel(grpDet, "MidLandNote", 14, 120, 446, 36, new Font("Segoe UI", 8.2f, FontStyle.Italic));
            lblNote.ForeColor = SystemColors.GrayText;

            AddTransparentSchematic(_tabMidLand, _picMidLand, "picMidLand", 494, 166);
        }

        // ============================================================
        // SEKME 6: UST SAHANLIK
        // ============================================================
        private void BuildTopLandingTab()
        {
            _tabTopLand = NewTab("TabTopLand");
            TextBox d1 = null, d2 = null;
            CheckBox dc1 = null, dc2 = null;

            GroupBox grpCfg = AddLocalizedGroup(_tabTopLand, "GrpTopLandCfg", 8, 8, 940, 56);
            AddInlineCombo(_tabTopLand, grpCfg, ref _cmbTopLandOn, ref _chkTopLandOn, "TopLandOn", "TopLandOn", 12, 22, 148, 100, new[] { T("No"), T("Yes") }, 0);
            _cmbTopLandOn.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddInlineText(_tabTopLand, grpCfg, ref _txtTopLandLen, ref _chkTopLandLen, "TopLandLen", "TopLandLen", "Distance", 300, 22, 174, 100, "500");

            GroupBox grpMem = AddLocalizedGroup(_tabTopLand, "GrpTopLandMembers", 8, 72, 940, 140);
            AddPartTableHeaders(grpMem, 22);
            AddFullPartRow(_tabTopLand, grpMem, 40, "RowLandFrame",
                ref _txtTLndProf, ref _chkTLndProf, "TLndProf", "PL10*180",
                ref _txtTLndMat, ref _chkTLndMat, "TLndMat", "S235JR",
                ref _cmbTLndRot, ref _chkTLndRot, "TLndRot",
                ref _txtTLndCls, ref _chkTLndCls, "TLndCls", "95",
                ref _txtTLndName, ref _chkTLndName, "TLndName", "UST_SAHANLIK",
                ref _txtTLndPartPre, ref _chkTLndPartPre, "TLndPartPre", "P",
                ref _txtTLndPartNo, ref _chkTLndPartNo, "TLndPartNo", "1",
                true,
                ref _txtTLndAsmPre, ref _chkTLndAsmPre, "TLndAsmPre", "HOP",
                ref _txtTLndAsmNo, ref _chkTLndAsmNo, "TLndAsmNo", "1");

            AddFullPartRow(_tabTopLand, grpMem, 70, "RowLandStiff",
                ref _txtTLStfProf, ref _chkTLStfProf, "TLStfProf", "P40*40*2",
                ref _txtTLStfMat, ref _chkTLStfMat, "TLStfMat", "S235JR",
                ref _cmbTLStfRot, ref _chkTLStfRot, "TLStfRot",
                ref _txtTLStfCls, ref _chkTLStfCls, "TLStfCls", "95",
                ref _txtTLStfName, ref _chkTLStfName, "TLStfName", "USH_KAYIT",
                ref _txtTLStfPre, ref _chkTLStfPre, "TLStfPre", "P",
                ref _txtTLStfNo, ref _chkTLStfNo, "TLStfNo", "1",
                false,
                ref d1, ref dc1, null, null,
                ref d2, ref dc2, null, null);

            AddCoverPlateRow(_tabTopLand, grpMem, 100,
                ref _txtTLPltThk, ref _chkTLPltThk, "TLPltThk", "6",
                ref _txtTLPltGap, ref _chkTLPltGap, "TLPltGap", "0",
                ref _txtTLPltMat, ref _chkTLPltMat, "TLPltMat", "S235JR",
                ref _cmbTLPltOn, ref _chkTLPltOn, "TLPltOn", 0,
                ref _txtTLPltCls, ref _chkTLPltCls, "TLPltCls", "95",
                ref _txtTLPltName, ref _chkTLPltName, "TLPltName", "UST_SH_SAC",
                ref _txtTLPltPre, ref _chkTLPltPre, "TLPltPre", "PLK",
                ref _txtTLPltNo, ref _chkTLPltNo, "TLPltNo", "1");

            GroupBox grpDet = AddLocalizedGroup(_tabTopLand, "GrpTopLandDetails", 8, 222, 474, 132);
            AddRowCombo(_tabTopLand, grpDet, ref _cmbTLndCorner, ref _chkTLndCorner, "LandCorner", "TLndCorner", 24, new[] { T("Corner0"), T("Corner1") }, 1, 195);
            AddRowText(_tabTopLand, grpDet, ref _txtTLStfCnt, ref _chkTLStfCnt, "LStfCount", "TLStfCnt", "Integer", 54, "3", 110);
            AddRowCombo(_tabTopLand, grpDet, ref _cmbTLStfDir, ref _chkTLStfDir, "LStfDir", "TLStfDir", 84, new[] { T("StiffDir0"), T("StiffDir1") }, 1, 195);

            AddTransparentSchematic(_tabTopLand, _picTopLand, "picTopLand", 494, 224);
        }

        // ============================================================
        // SEKME 8: KORKULUK GENEL, SABLON & UC DONUSLERI (STEELSTAIRPRO V2.0)
        // ============================================================
        private void BuildRailingTab()
        {
            _tabRailing = NewTab("TabRailing");

            // Ust grup: Hazir Sablonlar + Sol/Sag bagimsiz secim
            GroupBox grpPre = AddLocalizedGroup(_tabRailing, "GrpRailPreset", 8, 6, 940, 88);
            AddLocalizedLabel(grpPre, "RlPresetLbl", 12, 24, 108, 18, Font);
            _cmbRlPreset = new ComboBox { Name = "cmbRlPreset", DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(124, 21), Size = new Size(340, 22), Font = Font };
            _cmbRlPreset.Items.AddRange(new object[] { T("RlPre0"), T("RlPre1"), T("RlPre2"), T("RlPre3"), T("RlPre4") });
            _cmbRlPreset.SelectedIndex = 0;
            grpPre.Controls.Add(_cmbRlPreset);

            _btnApplyRlPreset = new Button { Name = "btnApplyRlPreset", Text = T("RlPresetBtn"), Location = new Point(474, 20), Size = new Size(134, 24), Font = Font };
            _btnApplyRlPreset.Click += OnApplyRailingPresetClick;
            grpPre.Controls.Add(_btnApplyRlPreset);

            AddInlineCombo(_tabRailing, grpPre, ref _cmbRlLeftMode, ref _chkRlLeftMode, "RlLeftMode", "RlLeftMode", 12, 54, 92, 168,
                new[] { T("RlSideCfg0"), T("RlSideCfg1"), T("RlSideCfg2") }, 1);
            _cmbRlLeftMode.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddInlineCombo(_tabRailing, grpPre, ref _cmbRlRightMode, ref _chkRlRightMode, "RlRightMode", "RlRightMode", 310, 54, 92, 168,
                new[] { T("RlSideCfg0"), T("RlSideCfg1"), T("RlSideCfg2") }, 1);
            _cmbRlRightMode.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddInlineCombo(_tabRailing, grpPre, ref _cmbRailAsmMode, ref _chkRailAsmMode, "RailAsmMode", "RailAsmMode", 610, 54, 118, 190,
                new[] { T("RailAsm0"), T("RailAsm1"), T("RailAsm2") }, 0);

            // Sol alt: Yukseklikler, Gecis, Kose, Uc Donusleri
            GroupBox grpGeo = AddLocalizedGroup(_tabRailing, "GrpRailGeo", 8, 102, 474, 412);
            AddInlineText(_tabRailing, grpGeo, ref _txtRailFlightH, ref _chkRailFlightH, "RailFlightH", "RailFlightH", "Distance", 12, 24, 134, 62, "950");
            AddInlineText(_tabRailing, grpGeo, ref _txtRailLandH, ref _chkRailLandH, "RailLandH", "RailLandH", "Distance", 236, 24, 134, 62, "1100");

            AddRowCombo(_tabRailing, grpGeo, ref _cmbRlTransMode, ref _chkRlTransMode, "RlTransMode", "RlTransMode", 54,
                new[] { T("RlTrn0"), T("RlTrn1"), T("RlTrn2") }, 0, 232);

            AddInlineText(_tabRailing, grpGeo, ref _txtRlStartOff, ref _chkRlStartOff, "RlStartOff", "RlStartOff", "Distance", 12, 86, 134, 62, "60");
            AddInlineText(_tabRailing, grpGeo, ref _txtRlEndOff, ref _chkRlEndOff, "RlEndOff", "RlEndOff", "Distance", 236, 86, 134, 62, "60");

            AddInlineCombo(_tabRailing, grpGeo, ref _cmbRailLandBack, ref _chkRailLandBack, "RailLandBack", "RailLandBack", 12, 118, 134, 62,
                new[] { T("No"), T("Yes") }, 1);
            AddInlineCombo(_tabRailing, grpGeo, ref _cmbRailTopSides, ref _chkRailTopSides, "RailTopSides", "RailTopSides", 236, 118, 110, 108,
                new[] { T("RailTopS0"), T("RailTopS1"), T("RailTopS2") }, 0);

            AddInlineCombo(_tabRailing, grpGeo, ref _cmbRailCorner, ref _chkRailCorner, "RailCorner", "RailCorner", 12, 154, 128, 148,
                new[] { T("RailCor0"), T("RailCor1") }, 0);
            _cmbRailCorner.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddInlineText(_tabRailing, grpGeo, ref _txtRailBendR, ref _chkRailBendR, "RailBendR", "RailBendR", "Distance", 312, 154, 72, 62, "70");

            AddRowCombo(_tabRailing, grpGeo, ref _cmbRailStartEnd, ref _chkRailStartEnd, "RailStartEnd", "RailStartEnd", 190,
                new[] { T("RailEnd0"), T("RailEnd1"), T("RailEnd2"), T("RailEnd3"), T("RailEnd4") }, 0, 232);
            _cmbRailStartEnd.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddRowCombo(_tabRailing, grpGeo, ref _cmbRailTopEnd, ref _chkRailTopEnd, "RailTopEnd", "RailTopEnd", 222,
                new[] { T("RailEnd0"), T("RailEnd1"), T("RailEnd2"), T("RailEnd3"), T("RailEnd4") }, 1, 232);
            _cmbRailTopEnd.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddInlineText(_tabRailing, grpGeo, ref _txtRailEndExt, ref _chkRailEndExt, "RailEndExt", "RailEndExt", "Distance", 12, 256, 134, 62, "250");
            AddInlineCombo(_tabRailing, grpGeo, ref _cmbRlEndCaps, ref _chkRlEndCaps, "RlEndCaps", "RlEndCaps", 236, 256, 134, 62,
                new[] { T("No"), T("Yes") }, 0);

            AddTransparentSchematic(_tabRailing, _picRailing, "picRailing", 494, 160);
        }

        private void OnApplyRailingPresetClick(object sender, EventArgs e)
        {
            if (_cmbRlPreset == null || _cmbRlPreset.SelectedIndex < 0) return;
            var preset = RailingPresets.GetPresetValues(_cmbRlPreset.SelectedIndex);
            _loading = true;
            try
            {
                foreach (var kv in preset)
                {
                    FieldBinding fb;
                    if (!_fields.TryGetValue(kv.Key, out fb)) continue;
                    var tb = fb.Input as TextBox;
                    if (tb != null) tb.Text = kv.Value;
                    var cb = fb.Input as ComboBox;
                    if (cb != null)
                    {
                        int idx;
                        if (int.TryParse(kv.Value, out idx) && idx >= 0 && idx < cb.Items.Count)
                            cb.SelectedIndex = idx;
                    }
                }
            }
            finally { _loading = false; }
            // Sablon taraf secimine karismaz; iki taraf da kapaliysa gorunsun diye ikisi de acilir
            if (_cmbRlLeftMode.SelectedIndex <= 0 && _cmbRlRightMode.SelectedIndex <= 0)
            {
                _cmbRlLeftMode.SelectedIndex = 1;
                _cmbRlRightMode.SelectedIndex = 1;
            }
            UpdateFieldStates();
        }

        // ============================================================
        // SEKME 9: DIKME & LİMON BAĞLANTISI (STEELSTAIRPRO V2.0)
        // ============================================================
        private void BuildRailingPostsTab()
        {
            _tabRailPosts = NewTab("TabRailPosts");
            TextBox d1 = null, d2 = null;
            CheckBox dc1 = null, dc2 = null;

            // Ust grup: Dikme profili (rotasyon dahil) + Dikme tipi & dagilim
            GroupBox grpPost = AddLocalizedGroup(_tabRailPosts, "GrpRailPostCfg", 8, 6, 940, 128);
            AddPartTableHeaders(grpPost, 18);
            AddFullPartRow(_tabRailPosts, grpPost, 36, "RowRailPost",
                ref _txtRlPostProf, ref _chkRlPostProf, "RlPostProf", "D42.4*3.2",
                ref _txtRlPostMat, ref _chkRlPostMat, "RlPostMat", "S235JR",
                ref _cmbRlPostRot, ref _chkRlPostRot, "RlPostRot",
                ref _txtRlPostCls, ref _chkRlPostCls, "RlPostCls", "7",
                ref _txtRlPostName, ref _chkRlPostName, "RlPostName", "DIKME",
                ref _txtRlPostPre, ref _chkRlPostPre, "RlPostPre", "KD",
                ref _txtRlPostNo, ref _chkRlPostNo, "RlPostNo", "1",
                false, ref d1, ref dc1, null, null, ref d2, ref dc2, null, null);

            AddInlineCombo(_tabRailPosts, grpPost, ref _cmbRlPostStyle, ref _chkRlPostStyle, "RlPostStyle", "RlPostStyle", 8, 68, 96, 178,
                new[] { T("RlPSty0"), T("RlPSty1") }, 0);
            _cmbRlPostStyle.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddInlineText(_tabRailPosts, grpPost, ref _txtRlTwinGap, ref _chkRlTwinGap, "RlTwinGap", "RlTwinGap", "Distance", 312, 68, 42, 48, "20");

            AddInlineCombo(_tabRailPosts, grpPost, ref _cmbRlSpcMode, ref _chkRlSpcMode, "RlSpcMode", "RlSpcMode", 424, 68, 108, 186,
                new[] { T("RlSpc0"), T("RlSpc1"), T("RlSpc2"), T("RlSpc3") }, 0);
            _cmbRlSpcMode.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddInlineText(_tabRailPosts, grpPost, ref _txtRailPostSpc, ref _chkRailPostSpc, "RailPostSpc", "RailPostSpc", "Distance", 8, 98, 96, 56, "1200");
            AddInlineText(_tabRailPosts, grpPost, ref _txtRlFixCnt, ref _chkRlFixCnt, "RlFixCnt", "RlFixCnt", "Integer", 190, 98, 46, 44, "3");
            AddInlineText(_tabRailPosts, grpPost, ref _txtRlEveryNTrd, ref _chkRlEveryNTrd, "RlEveryNTrd", "RlEveryNTrd", "Integer", 312, 98, 52, 44, "3");
            AddInlineText(_tabRailPosts, grpPost, ref _txtRlSpcList, ref _chkRlSpcList, "RlSpcList", "RlSpcList", "String", 424, 98, 42, 240, "");

            // Orta grup: Baglanti plakasi ozellikleri
            GroupBox grpPlt = AddLocalizedGroup(_tabRailPosts, "GrpRailConnPart", 8, 140, 940, 74);
            var fH = new Font("Segoe UI", 8.0f, FontStyle.Bold);
            AddLocalizedLabel(grpPlt, "ColElement", 8, 18, 74, 16, fH);
            AddLocalizedLabel(grpPlt, "ColSizeDim", 104, 18, 200, 16, fH);
            AddLocalizedLabel(grpPlt, "ColMaterial", 322, 18, 80, 16, fH);
            AddLocalizedLabel(grpPlt, "ColClass", 430, 18, 48, 16, fH);
            AddLocalizedLabel(grpPlt, "ColName", 494, 18, 108, 16, fH);
            AddLocalizedLabel(grpPlt, "ColPartPos", 624, 18, 130, 16, fH);

            AddPlatePartRow(_tabRailPosts, grpPlt, 38, "RowRailMntPlt",
                ref _txtRlPltThk, ref _chkRlPltThk, "RlPltThk", "10",
                ref _txtRlPltW, ref _chkRlPltW, "RlPltW", "120",
                ref _txtRlPltL, ref _chkRlPltL, "RlPltL", "160",
                ref _txtRlPltMat, ref _chkRlPltMat, "RlPltMat", "S235JR",
                ref _txtRlPltCls, ref _chkRlPltCls, "RlPltCls", "3",
                ref _txtRlPltName, ref _chkRlPltName, "RlPltName", "KORK_PL",
                ref _txtRlPltPre, ref _chkRlPltPre, "RlPltPre", "KPL",
                ref _txtRlPltNo, ref _chkRlPltNo, "RlPltNo", "1");

            // Sol alt: Baglanti tipleri + civatalar
            GroupBox grpMnt = AddLocalizedGroup(_tabRailPosts, "GrpRailMountGeo", 8, 220, 474, 300);
            AddRowImgCombo(_tabRailPosts, grpMnt, ref _cmbRlMountType, ref _chkRlMountType, "RlMountType", "RlMountType", 18, 118, 144, 316);
            _cmbRlMountType.AddItem(T("RlMnt0"), "rl_mount_auto");
            _cmbRlMountType.AddItem(T("RlMnt1"), "rl_mount_topweld");
            _cmbRlMountType.AddItem(T("RlMnt2"), "rl_mount_topbp");
            _cmbRlMountType.AddItem(T("RlMnt3"), "rl_mount_sideplt");
            _cmbRlMountType.AddItem(T("RlMnt4"), "rl_mount_standoff");
            _cmbRlMountType.AddItem(T("RlMnt5"), "rl_mount_treadside");
            _cmbRlMountType.AddItem(T("RlMnt6"), "rl_mount_angle");
            _cmbRlMountType.AddItem(T("RlMnt7"), "rl_mount_treadside");
            _cmbRlMountType.SelectedIndex = 0;
            _cmbRlMountType.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddInlineCombo(_tabRailPosts, grpMnt, ref _cmbRlLandMount, ref _chkRlLandMount, "RlLandMount", "RlLandMount", 12, 70, 108, 152,
                new[] { T("RlLMnt0"), T("RlLMnt1"), T("RlLMnt2"), T("RlLMnt3"), T("RlLMnt4"), T("RlLMnt5") }, 0);
            _cmbRlLandMount.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddInlineCombo(_tabRailPosts, grpMnt, ref _cmbRlBpCover, ref _chkRlBpCover, "RlBpCover", "RlBpCover", 300, 70, 92, 60,
                new[] { T("No"), T("Yes") }, 0);

            AddInlineText(_tabRailPosts, grpMnt, ref _txtRlSideOff, ref _chkRlSideOff, "RlSideOff", "RlSideOff", "Distance", 12, 102, 118, 66, "40");
            AddInlineText(_tabRailPosts, grpMnt, ref _txtRlPostDrop, ref _chkRlPostDrop, "RlPostDrop", "RlPostDrop", "Distance", 242, 102, 118, 66, "150");

            AddInlineCombo(_tabRailPosts, grpMnt, ref _cmbRlBoltMode, ref _chkRlBoltMode, "BoltMode", "RlBoltMode", 12, 138, 118, 140,
                new[] { T("BoltMode0"), T("BoltMode1"), T("BoltMode2") }, 1);
            _cmbRlBoltMode.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddInlineText(_tabRailPosts, grpMnt, ref _txtRlBoltDia, ref _chkRlBoltDia, "BoltDia", "RlBoltDia", "Distance", 300, 138, 62, 66, "12");

            AddInlineText(_tabRailPosts, grpMnt, ref _txtRlBoltX, ref _chkRlBoltX, "RlBoltX", "RlBoltX", "String", 12, 170, 72, 104, "80");
            AddInlineText(_tabRailPosts, grpMnt, ref _txtRlBoltY, ref _chkRlBoltY, "RlBoltY", "RlBoltY", "String", 232, 170, 72, 104, "100");
            AddRowText(_tabRailPosts, grpMnt, ref _txtRlBoltDel, ref _chkRlBoltDel, "RlBoltDel", "RlBoltDel", "String", 202, "", 160);

            Label lblRlDelHint = AddLocalizedLabel(grpMnt, "BoltDelHint", 12, 236, 448, 38, new Font("Segoe UI", 8.2f, FontStyle.Italic));
            lblRlDelHint.ForeColor = SystemColors.GrayText;

            AddTransparentSchematic(_tabRailPosts, _picRailPosts, "picRailPosts", 494, 240);
        }

        // ============================================================
        // SEKME 10: KAYITLAR, DOLGU, TUTUNMA & PANELLER (STEELSTAIRPRO V2.0)
        // ============================================================
        private void BuildRailingInfillTab()
        {
            _tabRailInfill = NewTab("TabRailInfill");
            TextBox d1 = null, d2 = null;
            CheckBox dc1 = null, dc2 = null;

            // Ust grup: Kupeste, Ara Kayit, Parmaklik (ROTASYON DAHIL) + Tekmelik
            GroupBox grpMem = AddLocalizedGroup(_tabRailInfill, "GrpRailMembers", 8, 6, 940, 152);
            AddPartTableHeaders(grpMem, 18);

            AddFullPartRow(_tabRailInfill, grpMem, 36, "RowRailTop",
                ref _txtRlTopProf, ref _chkRlTopProf, "RlTopProf", "D42.4*3.2",
                ref _txtRlTopMat, ref _chkRlTopMat, "RlTopMat", "S235JR",
                ref _cmbRlTopRot, ref _chkRlTopRot, "RlTopRot",
                ref _txtRlTopCls, ref _chkRlTopCls, "RlTopCls", "7",
                ref _txtRlTopName, ref _chkRlTopName, "RlTopName", "KUPESTE",
                ref _txtRlTopPre, ref _chkRlTopPre, "RlTopPre", "KP",
                ref _txtRlTopNo, ref _chkRlTopNo, "RlTopNo", "1",
                true,
                ref _txtRlAsmPre, ref _chkRlAsmPre, "RlAsmPre", "KRK",
                ref _txtRlAsmNo, ref _chkRlAsmNo, "RlAsmNo", "1");

            AddFullPartRow(_tabRailInfill, grpMem, 64, "RowRailMid",
                ref _txtRlMidProf, ref _chkRlMidProf, "RlMidProf", "D33.7*2.6",
                ref _txtRlMidMat, ref _chkRlMidMat, "RlMidMat", "S235JR",
                ref _cmbRlMidRot, ref _chkRlMidRot, "RlMidRot",
                ref _txtRlMidCls, ref _chkRlMidCls, "RlMidCls", "7",
                ref _txtRlMidName, ref _chkRlMidName, "RlMidName", "ARA_KAYIT",
                ref _txtRlMidPre, ref _chkRlMidPre, "RlMidPre", "KA",
                ref _txtRlMidNo, ref _chkRlMidNo, "RlMidNo", "1",
                false, ref d1, ref dc1, null, null, ref d2, ref dc2, null, null);

            AddFullPartRow(_tabRailInfill, grpMem, 92, "RowRailBal",
                ref _txtRlBalProf, ref _chkRlBalProf, "RlBalProf", "P20*20*2",
                ref _txtRlBalMat, ref _chkRlBalMat, "RlBalMat", "S235JR",
                ref _cmbRlBalRot, ref _chkRlBalRot, "RlBalRot",
                ref _txtRlBalCls, ref _chkRlBalCls, "RlBalCls", "7",
                ref _txtRlBalName, ref _chkRlBalName, "RlBalName", "PARMAKLIK",
                ref _txtRlBalPre, ref _chkRlBalPre, "RlBalPre", "KB",
                ref _txtRlBalNo, ref _chkRlBalNo, "RlBalNo", "1",
                false, ref d1, ref dc1, null, null, ref d2, ref dc2, null, null);

            // Tekmelik (Kickplate) satiri
            Label lblKick = AddLocalizedLabel(grpMem, "RowRailKick", 8, 124, 68, 18, Font);
            AddInlineCombo(_tabRailInfill, grpMem, ref _cmbRailKickMode, ref _chkRailKickMode, "", "RailKickMode", 78, 121, 0, 124,
                new[] { T("RailKick0"), T("RailKick1"), T("RailKick2") }, 1);
            _cmbRailKickMode.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddInlineText(_tabRailInfill, grpMem, ref _txtRailKickH, ref _chkRailKickH, "RailKickH", "RailKickH", "Distance", 224, 122, 16, 40, "100");
            AddInlineText(_tabRailInfill, grpMem, ref _txtRailKickThk, ref _chkRailKickThk, "RailKickThk", "RailKickThk", "Distance", 300, 122, 14, 34, "5");
            AddInlineText(_tabRailInfill, grpMem, ref _txtRailKickGap, ref _chkRailKickGap, "RailKickGap", "RailKickGap", "Distance", 370, 122, 32, 34, "10");

            _chkRlKickCls = MakeFilter(grpMem, "RlKickCls", 460, 125);
            _txtRlKickCls = new TextBox { Location = new Point(478, 122), Size = new Size(32, 22), Text = "7", Font = Font };
            grpMem.Controls.Add(_txtRlKickCls);
            BindControl(_txtRlKickCls, "RlKickCls", "String", "Text");
            Reg("RlKickCls", _tabRailInfill, lblKick, _txtRlKickCls, _chkRlKickCls, null);

            _chkRlKickName = MakeFilter(grpMem, "RlKickName", 518, 125);
            _txtRlKickName = new TextBox { Location = new Point(536, 122), Size = new Size(88, 22), Text = "TEKMELIK", Font = Font };
            grpMem.Controls.Add(_txtRlKickName);
            BindControl(_txtRlKickName, "RlKickName", "String", "Text");
            Reg("RlKickName", _tabRailInfill, null, _txtRlKickName, _chkRlKickName, null);

            _chkRlKickPre = MakeFilter(grpMem, "RlKickPre", 634, 125);
            _txtRlKickPre = new TextBox { Location = new Point(652, 122), Size = new Size(48, 22), Text = "KT", Font = Font };
            grpMem.Controls.Add(_txtRlKickPre);
            BindControl(_txtRlKickPre, "RlKickPre", "String", "Text");
            Reg("RlKickPre", _tabRailInfill, null, _txtRlKickPre, _chkRlKickPre, null);

            // Sol alt: Kayit birlesimi, Dolgu tipi, Alt kayit, Tutunma, Panel ayarlari
            GroupBox grpInf = AddLocalizedGroup(_tabRailInfill, "GrpRailInfillCfg", 8, 164, 474, 356);
            AddRowCombo(_tabRailInfill, grpInf, ref _cmbRlRailMount, ref _chkRlRailMount, "RlRailMount", "RlRailMount", 20,
                new[] { T("RlRMnt0"), T("RlRMnt1"), T("RlRMnt2"), T("RlRMnt3") }, 0, 232);
            AddRowCombo(_tabRailInfill, grpInf, ref _cmbRailInfill, ref _chkRailInfill, "RailInfill", "RailInfill", 48,
                new[] { T("RailInf0"), T("RailInf1"), T("RailInf2"), T("RailInf3"), T("RailInf4"), T("RailInf5") }, 0, 232);
            _cmbRailInfill.SelectedIndexChanged += delegate { UpdateFieldStates(); };

            AddInlineText(_tabRailInfill, grpInf, ref _txtRailMidCnt, ref _chkRailMidCnt, "RailMidCnt", "RailMidCnt", "Integer", 12, 80, 96, 44, "2");
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlMidHList, ref _chkRlMidHList, "RlMidHList", "RlMidHList", "String", 184, 80, 76, 178, "");

            AddInlineCombo(_tabRailInfill, grpInf, ref _cmbRlBotRailOn, ref _chkRlBotRailOn, "RlBotRailOn", "RlBotRailOn", 12, 110, 96, 72,
                new[] { T("No"), T("Yes") }, 0);
            _cmbRlBotRailOn.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlBotClear, ref _chkRlBotClear, "RlBotClear", "RlBotClear", "Distance", 216, 110, 44, 54, "100");

            AddInlineText(_tabRailInfill, grpInf, ref _txtRailBalGap, ref _chkRailBalGap, "RailBalGap", "RailBalGap", "Distance", 12, 140, 96, 54, "115");
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlBalPerStp, ref _chkRlBalPerStp, "RlBalPerStp", "RlBalPerStp", "Integer", 216, 140, 56, 44, "2");

            // Ofsetli Tutunma Kupestesi (Grab Rail)
            AddInlineCombo(_tabRailInfill, grpInf, ref _cmbRlGrabOn, ref _chkRlGrabOn, "RlGrabOn", "RlGrabOn", 12, 176, 114, 62,
                new[] { T("No"), T("Yes") }, 0);
            _cmbRlGrabOn.SelectedIndexChanged += delegate { UpdateFieldStates(); };
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlGrabProf, ref _chkRlGrabProf, "RlGrabProf", "RlGrabProf", "String", 216, 176, 44, 112, "D33.7*2.6");
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlGrabOff, ref _chkRlGrabOff, "RlGrabOff", "RlGrabOff", "Distance", 12, 206, 96, 54, "65");
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlGrabZOff, ref _chkRlGrabZOff, "RlGrabZOff", "RlGrabZOff", "Distance", 216, 206, 44, 54, "-50");

            // Kaset Hasir / Cam Panel ayarlari
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlPanFrmPrf, ref _chkRlPanFrmPrf, "RlPanFrmPrf", "RlPanFrmPrf", "String", 12, 244, 56, 100, "P25*25*2");
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlPanMat, ref _chkRlPanMat, "RlPanMat", "RlPanMat", "String", 204, 244, 44, 88, "GLASS");
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlPanThk, ref _chkRlPanThk, "RlPanThk", "RlPanThk", "Distance", 12, 276, 42, 48, "12");
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlPanGap, ref _chkRlPanGap, "RlPanGap", "RlPanGap", "Distance", 136, 276, 44, 48, "25");
            AddInlineText(_tabRailInfill, grpInf, ref _txtRlPanCls, ref _chkRlPanCls, "RlPanCls", "RlPanCls", "String", 264, 276, 36, 44, "12");

            AddTransparentSchematic(_tabRailInfill, _picRailInfill, "picRailInfill", 494, 204);
        }

        // ---------- canli dil degisimi (EN <-> TR) ----------
        protected virtual void ApplyLanguage()
        {
            _loading = true;
            try
            {
                Text = T("FormTitle");
                _tabGeo.Text = T("TabGeo");
                _tabStr.Text = T("TabStringer");
                _tabEndsCols.Text = T("TabEndsCols");
                _tabPlatesBolts.Text = T("TabPlatesBolts");
                _tabTrd.Text = T("TabTreads");
                _tabMidLand.Text = T("TabMidLand");
                _tabTopLand.Text = T("TabTopLand");
                _tabRailing.Text = T("TabRailing");
                _tabRailPosts.Text = T("TabRailPosts");
                _tabRailInfill.Text = T("TabRailInfill");
                _lblLang.Text = T("LangLabel");
                _btnApplyRecRiser.Text = T("BtnRecommend");
                if (_btnApplyRlPreset != null) _btnApplyRlPreset.Text = T("RlPresetBtn");

                foreach (var kv in _i18nControls)
                    kv.Key.Text = T(kv.Value).Replace("&", "&&");

                _cmbLayout.SetItemTexts(new[]
                {
                    T("Layout0"), T("Layout1"), T("Layout2"), T("Layout3"), T("Layout4"),
                    T("Layout5"), T("Layout6"), T("Layout7"), T("Layout8"), T("Layout9")
                });
                _cmbStringer.SetItemTexts(new[] { T("Str0"), T("Str1"), T("Str2"), T("Str3") });
                _cmbPlStartSty.SetItemTexts(new[] { T("PlStart0"), T("PlStart1"), T("PlStart2"), T("PlStart3"), T("PlStart4"), T("PlStart5") });
                _cmbPlEndSty.SetItemTexts(new[] { T("PlEnd0"), T("PlEnd1"), T("PlEnd2"), T("PlEnd3"), T("PlEnd4"), T("PlEnd5") });
                _cmbTread.SetItemTexts(new[] { T("Trd0"), T("Trd1") });
                _cmbRlMountType.SetItemTexts(new[] { T("RlMnt0"), T("RlMnt1"), T("RlMnt2"), T("RlMnt3"), T("RlMnt4"), T("RlMnt5"), T("RlMnt6"), T("RlMnt7") });

                var yesNo = new[] { T("No"), T("Yes") };
                var corners = new[] { T("Corner0"), T("Corner1") };
                var dirs2 = new[] { T("StiffDir0"), T("StiffDir1") };
                var rots = new[] { T("Rot0"), T("Rot1"), T("Rot2"), T("Rot3") };

                UpdateComboItems(_cmbUseCustomElev, new[] { T("ElevFromPts"), T("ElevManual") });
                UpdateComboItems(_cmbAutoRiser, new[] { T("RiserManual"), T("RiserAuto") });
                UpdateComboItems(_cmbAutoGoing, yesNo);
                UpdateComboItems(_cmbTopTread, yesNo);
                UpdateComboItems(_cmbAnchorMode, new[] { T("Anchor0"), T("Anchor1") });
                UpdateComboItems(_cmbStrJoint, new[] { T("StrJoint0"), T("StrJoint1") });
                UpdateComboItems(_cmbSupportType, new[] { T("Sup0"), T("Sup1") });
                UpdateComboItems(_cmbBasePltOn, new[] { T("BotConn0"), T("BotConn1"), T("BotConn2"), T("BotConn3") });
                UpdateComboItems(_cmbStrTopConn, new[] { T("TopConn0"), T("TopConn1"), T("TopConn2"), T("TopConn3") });
                UpdateComboItems(_cmbColBpOn, yesNo);
                UpdateComboItems(_cmbBoltMode, new[] { T("BoltMode0"), T("BoltMode1"), T("BoltMode2") });
                UpdateComboItems(_cmbColMode, new[] { T("ColMode0"), T("ColMode1"), T("ColMode2"), T("ColMode3") });
                UpdateComboItems(_cmbTreadCorner, corners);
                UpdateComboItems(_cmbTrdAsmMode, new[] { T("TrdAsm0"), T("TrdAsm1"), T("TrdAsm2") });
                UpdateComboItems(_cmbWinderStiffDir, new[] { T("StiffDir0"), T("StiffDir1"), T("StiffDir2") });
                UpdateComboItems(_cmbTreadCoverOn, yesNo);
                UpdateComboItems(_cmbLandCorner, corners);
                UpdateComboItems(_cmbLStfDir, dirs2);
                UpdateComboItems(_cmbLandPlateOn, yesNo);
                UpdateComboItems(_cmbTopLandOn, yesNo);
                UpdateComboItems(_cmbTLndCorner, corners);
                UpdateComboItems(_cmbTLStfDir, dirs2);
                UpdateComboItems(_cmbTLPltOn, yesNo);
                UpdateComboItems(_cmbRlPreset, new[] { T("RlPre0"), T("RlPre1"), T("RlPre2"), T("RlPre3"), T("RlPre4") });
                var sideCfgs = new[] { T("RlSideCfg0"), T("RlSideCfg1"), T("RlSideCfg2") };
                UpdateComboItems(_cmbRlLeftMode, sideCfgs);
                UpdateComboItems(_cmbRlRightMode, sideCfgs);
                UpdateComboItems(_cmbRlTransMode, new[] { T("RlTrn0"), T("RlTrn1"), T("RlTrn2") });
                UpdateComboItems(_cmbRlSpcMode, new[] { T("RlSpc0"), T("RlSpc1"), T("RlSpc2"), T("RlSpc3") });
                UpdateComboItems(_cmbRlPostStyle, new[] { T("RlPSty0"), T("RlPSty1") });
                UpdateComboItems(_cmbRlLandMount, new[] { T("RlLMnt0"), T("RlLMnt1"), T("RlLMnt2"), T("RlLMnt3"), T("RlLMnt4"), T("RlLMnt5") });
                UpdateComboItems(_cmbRlBpCover, yesNo);
                UpdateComboItems(_cmbRlRailMount, new[] { T("RlRMnt0"), T("RlRMnt1"), T("RlRMnt2"), T("RlRMnt3") });
                UpdateComboItems(_cmbRlBotRailOn, yesNo);
                UpdateComboItems(_cmbRlGrabOn, yesNo);
                UpdateComboItems(_cmbRlEndCaps, yesNo);
                UpdateComboItems(_cmbRailInfill, new[] { T("RailInf0"), T("RailInf1"), T("RailInf2"), T("RailInf3"), T("RailInf4"), T("RailInf5") });
                UpdateComboItems(_cmbRailLandBack, yesNo);
                UpdateComboItems(_cmbRailTopSides, new[] { T("RailTopS0"), T("RailTopS1"), T("RailTopS2") });
                UpdateComboItems(_cmbRailCorner, new[] { T("RailCor0"), T("RailCor1") });
                UpdateComboItems(_cmbRailStartEnd, new[] { T("RailEnd0"), T("RailEnd1"), T("RailEnd2"), T("RailEnd3"), T("RailEnd4") });
                UpdateComboItems(_cmbRailTopEnd, new[] { T("RailEnd0"), T("RailEnd1"), T("RailEnd2"), T("RailEnd3"), T("RailEnd4") });
                UpdateComboItems(_cmbRailAsmMode, new[] { T("RailAsm0"), T("RailAsm1"), T("RailAsm2") });
                UpdateComboItems(_cmbRailKickMode, new[] { T("RailKick0"), T("RailKick1"), T("RailKick2") });
                UpdateComboItems(_cmbRlBoltMode, new[] { T("BoltMode0"), T("BoltMode1"), T("BoltMode2") });

                UpdateComboItems(_cmbRlPostRot, rots);
                UpdateComboItems(_cmbRlTopRot, rots);
                UpdateComboItems(_cmbRlMidRot, rots);
                UpdateComboItems(_cmbRlBalRot, rots);

                UpdateComboItems(_cmbStringerRot, rots);
                UpdateComboItems(_cmbPedestalRot, rots);
                UpdateComboItems(_cmbColRot, rots);
                UpdateComboItems(_cmbTreadRot, rots);
                UpdateComboItems(_cmbStiffRot, rots);
                UpdateComboItems(_cmbLandRot, rots);
                UpdateComboItems(_cmbLStfRot, rots);
                UpdateComboItems(_cmbTLndRot, rots);
                UpdateComboItems(_cmbTLStfRot, rots);
            }
            finally
            {
                _loading = false;
            }
            UpdateRiserHint();
            if (_btnPreview != null) _btnPreview.Text = T(_previewOn ? "PrvHide" : "PrvShow");
            QueuePreview();
            UpdateSchematics();
        }

        protected static void UpdateComboItems(ComboBox cb, string[] texts)
        {
            if (cb == null) return;
            int idx = cb.SelectedIndex;
            cb.BeginUpdate();
            try
            {
                for (int i = 0; i < texts.Length && i < cb.Items.Count; i++)
                    cb.Items[i] = texts[i];
                if (idx >= 0 && idx < cb.Items.Count) cb.SelectedIndex = idx;
            }
            finally { cb.EndUpdate(); }
        }

        // ---------- Oner butonu & anlik Blondel kontrolu ----------
        private void OnRecommendRiserClick(object sender, EventArgs e)
        {
            double z1, z2;
            if (!TryGetEffectiveElevations(out z1, out z2) || z2 <= z1)
            {
                MessageBox.Show(T("RecNeedZ"), T("RecTitle"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            int rec = RiserCalculator.RecommendRiserCount(z2 - z1 - FirstRiserAddValue());
            _loading = true;
            try
            {
                _cmbAutoRiser.SelectedIndex = 0;
                _txtRiserCount.Text = rec.ToString(CultureInfo.InvariantCulture);
            }
            finally { _loading = false; }
            UpdateFieldStates();
            UpdateRiserHint();
        }

        private void SyncPickedElevationsIfPassive()
        {
            if (_cmbUseCustomElev == null || _cmbUseCustomElev.SelectedIndex != 0) return;
            double pz1, pz2;
            if (!UserDefaultsStore.TryLoadPickedElevations(out pz1, out pz2) || pz2 <= pz1) return;
            _loading = true;
            try
            {
                _txtStartElev.Text = pz1.ToString("0.##", CultureInfo.InvariantCulture);
                _txtEndElev.Text = pz2.ToString("0.##", CultureInfo.InvariantCulture);
            }
            finally
            {
                _loading = false;
            }
        }

        private bool TryGetEffectiveElevations(out double z1, out double z2)
        {
            if (TryParseDouble(_txtStartElev.Text, out z1) && TryParseDouble(_txtEndElev.Text, out z2) && z2 > z1)
                return true;
            return UserDefaultsStore.TryLoadPickedElevations(out z1, out z2) && z2 > z1;
        }

        // ---------- dinamik aktif/pasif ----------
        protected void SetEnabled(string attr, bool enabled)
        {
            FieldBinding f;
            if (!_fields.TryGetValue(attr, out f)) return;
            if (f.Input != null) f.Input.Enabled = enabled;
            // Filter CheckBox Tekla 19.0 uyumlulugu icin daima enabled kalir
            if (f.Extra != null) f.Extra.Enabled = enabled;
            if (f.Label != null) f.Label.ForeColor = enabled ? SystemColors.ControlText : SystemColors.GrayText;
        }

        private void CheckFilter(string attr)
        {
            FieldBinding f;
            if (_fields.TryGetValue(attr, out f) && f.Filter != null)
            {
                f.Filter.Checked = true;
#if !TEKLA_19
                try { SetFilterValue(attr, true); } catch { }
#endif
            }
        }

        protected virtual void UpdateFieldStates()
        {
            if (_loading || _cmbLayout == null || _cmbStringer == null || _cmbTread == null || _cmbTopLandOn == null) return;

            int layout = Math.Max(0, _cmbLayout.SelectedIndex);
            bool isStraight = (layout == 0);
            bool is90Landing = (layout == 1 || layout == 2);
            bool isWinder = (layout >= 3 && layout <= 6);
            bool is180 = (layout == 7 || layout == 8);
            bool isStraightLanding = (layout == 9);

            bool customElev = (_cmbUseCustomElev != null && _cmbUseCustomElev.SelectedIndex == 1);
            bool autoRiser = (_cmbAutoRiser != null && _cmbAutoRiser.SelectedIndex == 1);
            bool autoGoing = (_cmbAutoGoing != null && _cmbAutoGoing.SelectedIndex == 1);

            SetEnabled("StartElev", customElev);
            SetEnabled("EndElev", customElev);
            SetEnabled("RiserCount", !autoRiser);
            if (_btnApplyRecRiser != null) _btnApplyRecRiser.Enabled = true;
            SetEnabled("Going", !autoGoing);
            SetEnabled("FirstFlight", !isStraight);
            SetEnabled("LandingLength", is90Landing || is180 || isStraightLanding);
            SetEnabled("FlightGap", is180);

            int str = Math.Max(0, _cmbStringer.SelectedIndex);
            bool isMono = (str == 0);
            bool isDual = (str == 1);
            bool isPlateStraight = (str == 2);
            bool isPlateSawtooth = (str == 3);
            bool isPlate = isPlateStraight || isPlateSawtooth;
            bool isSeatPlate = (isMono || isDual) && (_cmbSupportType != null && _cmbSupportType.SelectedIndex == 1);
            bool isPedestal = (isMono || isDual) && !isSeatPlate;

            SetEnabled("StringerProfile", isMono || isDual);
            SetEnabled("StringerRot", isMono || isDual);
            SetEnabled("StrJoint", isMono || isDual);
            SetEnabled("SupportType", isMono || isDual);
            SetEnabled("PedestalProfile", isPedestal);
            SetEnabled("PedestalRot", isPedestal);
            SetEnabled("PedestalMaterial", isMono || isDual);
            SetEnabled("PedestalClass", isMono || isDual);
            SetEnabled("PedestalName", isMono || isDual);
            SetEnabled("PedPartPre", isMono || isDual);
            SetEnabled("PedPartNo", isMono || isDual);
            SetEnabled("SeatPlateThk", isSeatPlate);
            SetEnabled("SeatPlateChm", isSeatPlate);
            SetEnabled("SeatPlateGap", isSeatPlate);
            SetEnabled("SupportZGap", isMono || isDual);
            SetEnabled("EdgeOffset", isDual);

            SetEnabled("PlateThickness", isPlate);
            SetEnabled("PlateWidth", isPlateStraight);
            SetEnabled("PlateTopProj", isPlateStraight);
            SetEnabled("PlateWaist", isPlateSawtooth);

            int plStart = _cmbPlStartSty != null ? Math.Max(0, _cmbPlStartSty.SelectedIndex) : 0;
            int plEnd = _cmbPlEndSty != null ? Math.Max(0, _cmbPlEndSty.SelectedIndex) : 0;
            SetEnabled("PlStartSty", isPlate);
            SetEnabled("PlStartExt", isPlate && (plStart == 2 || plStart == 3 || plStart == 5));
            SetEnabled("PlStartZOff", isPlate);
            SetEnabled("PlEndSty", isPlate);
            SetEnabled("PlEndExt", isPlate && (plEnd == 2 || plEnd == 3 || plEnd == 4));
            SetEnabled("PlNotchH", isPlate && (plEnd == 3 || plEnd == 4));
            SetEnabled("PlEndZOff", isPlate);

            int botConn = _cmbBasePltOn != null ? Math.Max(0, _cmbBasePltOn.SelectedIndex) : 0;
            int topConn = _cmbStrTopConn != null ? Math.Max(0, _cmbStrTopConn.SelectedIndex) : 0;
            bool strPltOn = (botConn == 1 || botConn == 3 || topConn == 1 || topConn == 3);
            bool angOn = (botConn == 2 || botConn == 3 || topConn == 2);
            bool colBpOn = (_cmbColBpOn != null && _cmbColBpOn.SelectedIndex == 1);
            bool anyConn = strPltOn || angOn || colBpOn;
            bool boltOn = anyConn && (_cmbBoltMode != null && _cmbBoltMode.SelectedIndex > 0);

            SetEnabled("BasePltThk", strPltOn);
            SetEnabled("BasePltW", strPltOn);
            SetEnabled("BasePltL", strPltOn);
            SetEnabled("BpMat", strPltOn);
            SetEnabled("BpCls", strPltOn);
            SetEnabled("BpName", strPltOn);
            SetEnabled("BpPre", strPltOn);
            SetEnabled("BpNo", strPltOn);

            SetEnabled("ColBpThk", colBpOn);
            SetEnabled("ColBpW", colBpOn);
            SetEnabled("ColBpL", colBpOn);
            SetEnabled("ColBpMat", colBpOn);
            SetEnabled("ColBpCls", colBpOn);
            SetEnabled("ColBpName", colBpOn);
            SetEnabled("ColBpPre", colBpOn);
            SetEnabled("ColBpNo", colBpOn);

            SetEnabled("AngProf", angOn);
            SetEnabled("AngLen", angOn);
            SetEnabled("AngMat", angOn);
            SetEnabled("AngCls", angOn);
            SetEnabled("AngName", angOn);
            SetEnabled("AngPre", angOn);
            SetEnabled("AngNo", angOn);

            SetEnabled("BoltMode", anyConn);
            SetEnabled("BoltStd", boltOn);
            SetEnabled("BoltDia", boltOn);
            SetEnabled("BoltTol", boltOn);
            SetEnabled("BoltDistX", boltOn && (strPltOn || angOn));
            SetEnabled("BoltDistY", boltOn && strPltOn);
            SetEnabled("BoltDel", boltOn && (strPltOn || angOn));
            SetEnabled("ColBoltX", boltOn && colBpOn);
            SetEnabled("ColBoltY", boltOn && colBpOn);
            SetEnabled("ColBoltDel", boltOn && colBpOn);

            bool hasCols = (_cmbColMode != null && _cmbColMode.SelectedIndex > 0);
            SetEnabled("ColBaseOff", hasCols);
            SetEnabled("ColProf", hasCols);
            SetEnabled("ColMat", hasCols);
            SetEnabled("ColRot", hasCols);
            SetEnabled("ColCls", hasCols);
            SetEnabled("ColName", hasCols);
            SetEnabled("ColPartPre", hasCols);
            SetEnabled("ColPartNo", hasCols);
            SetEnabled("ColAsmPre", hasCols);
            SetEnabled("ColAsmNo", hasCols);

            int trd = Math.Max(0, _cmbTread.SelectedIndex);
            bool isFramed = (trd == 0);
            bool coverOn = isFramed && (_cmbTreadCoverOn != null && _cmbTreadCoverOn.SelectedIndex == 1);
            SetEnabled("TreadProfile", isFramed);
            SetEnabled("TreadRot", isFramed);
            SetEnabled("TreadCorner", isFramed);
            SetEnabled("WinderStiffDir", isFramed && isWinder);
            SetEnabled("StiffProfile", isFramed);
            SetEnabled("StiffMaterial", isFramed);
            SetEnabled("StiffRot", isFramed);
            SetEnabled("StiffClass", isFramed);
            SetEnabled("StiffName", isFramed);
            SetEnabled("StiffCount", isFramed);
            SetEnabled("StfPartPre", isFramed);
            SetEnabled("StfPartNo", isFramed);
            SetEnabled("TreadCoverOn", isFramed);
            SetEnabled("TreadCoverThk", coverOn);
            SetEnabled("TreadCoverGap", coverOn);
            SetEnabled("TCovMat", coverOn);
            SetEnabled("TCovCls", coverOn);
            SetEnabled("TCovName", coverOn);
            SetEnabled("TCovPre", coverOn);
            SetEnabled("TCovNo", coverOn);
            SetEnabled("TrdSideGap", true);
            SetEnabled("UBentThick", !isFramed);
            SetEnabled("UBentFront", !isFramed);
            SetEnabled("UBentBack", !isFramed);

            // Ara sahanlik (90°, 180° ve Duz+Sahanlik)
            bool hasMid = is90Landing || is180 || isStraightLanding;
            bool midPlateOn = hasMid && (_cmbLandPlateOn != null && _cmbLandPlateOn.SelectedIndex == 1);
            SetEnabled("LandProfile", hasMid);
            SetEnabled("LandMaterial", hasMid);
            SetEnabled("LandRot", hasMid);
            SetEnabled("LandClass", hasMid);
            SetEnabled("LandName", hasMid);
            SetEnabled("LndPartPre", hasMid);
            SetEnabled("LndPartNo", hasMid);
            SetEnabled("LndAsmPre", hasMid);
            SetEnabled("LndAsmNo", hasMid);
            SetEnabled("LStfProfile", hasMid);
            SetEnabled("LStfMaterial", hasMid);
            SetEnabled("LStfRot", hasMid);
            SetEnabled("LStfClass", hasMid);
            SetEnabled("LStfName", hasMid);
            SetEnabled("LStfPartPre", hasMid);
            SetEnabled("LStfPartNo", hasMid);
            SetEnabled("LandCorner", hasMid);
            SetEnabled("LStfCount", hasMid);
            SetEnabled("LStfDir", hasMid);
            SetEnabled("LandPlateOn", hasMid);
            SetEnabled("LandPlateThk", midPlateOn);
            SetEnabled("LandPlateGap", midPlateOn);
            SetEnabled("LPltMat", midPlateOn);
            SetEnabled("LPltCls", midPlateOn);
            SetEnabled("LPltName", midPlateOn);
            SetEnabled("LPltPre", midPlateOn);
            SetEnabled("LPltNo", midPlateOn);

            // Ust sahanlik (Bagimsiz)
            bool hasTop = (_cmbTopLandOn.SelectedIndex == 1);
            bool topPlateOn = hasTop && (_cmbTLPltOn != null && _cmbTLPltOn.SelectedIndex == 1);
            SetEnabled("TopLandLen", hasTop);
            SetEnabled("TLndProf", hasTop);
            SetEnabled("TLndMat", hasTop);
            SetEnabled("TLndRot", hasTop);
            SetEnabled("TLndCls", hasTop);
            SetEnabled("TLndName", hasTop);
            SetEnabled("TLndPartPre", hasTop);
            SetEnabled("TLndPartNo", hasTop);
            SetEnabled("TLndAsmPre", hasTop);
            SetEnabled("TLndAsmNo", hasTop);
            SetEnabled("TLStfProf", hasTop);
            SetEnabled("TLStfMat", hasTop);
            SetEnabled("TLStfRot", hasTop);
            SetEnabled("TLStfCls", hasTop);
            SetEnabled("TLStfName", hasTop);
            SetEnabled("TLStfPre", hasTop);
            SetEnabled("TLStfNo", hasTop);
            SetEnabled("TLndCorner", hasTop);
            SetEnabled("TLStfCnt", hasTop);
            SetEnabled("TLStfDir", hasTop);
            SetEnabled("TLPltOn", hasTop);
            SetEnabled("TLPltThk", topPlateOn);
            SetEnabled("TLPltGap", topPlateOn);
            SetEnabled("TLPltMat", topPlateOn);
            SetEnabled("TLPltCls", topPlateOn);
            SetEnabled("TLPltName", topPlateOn);
            SetEnabled("TLPltPre", topPlateOn);
            SetEnabled("TLPltNo", topPlateOn);

            // Korkuluk V2.0 Profesyonel (SteelStairPro)
            int lMode = _cmbRlLeftMode != null ? Math.Max(0, _cmbRlLeftMode.SelectedIndex) : 0;
            int rMode = _cmbRlRightMode != null ? Math.Max(0, _cmbRlRightMode.SelectedIndex) : 0;
            bool railOn = (lMode > 0 || rMode > 0);
            bool hasGuardrail = (lMode == 1 || rMode == 1);
            int rlInf = _cmbRailInfill != null ? Math.Max(0, _cmbRailInfill.SelectedIndex) : 0;
            bool hasMidRails = hasGuardrail && (rlInf == 0 || rlInf == 2);
            bool hasBayBal = hasGuardrail && (rlInf == 1 || rlInf == 2);
            bool hasStepBal = hasGuardrail && (rlInf == 3);
            bool hasAnyBal = hasBayBal || hasStepBal;
            bool hasMesh = hasGuardrail && (rlInf == 4);
            bool hasGlass = hasGuardrail && (rlInf == 5);
            bool hasPanel = hasMesh || hasGlass;
            bool isBentCorner = railOn && (_cmbRailCorner != null && _cmbRailCorner.SelectedIndex == 1);
            int rlStart = _cmbRailStartEnd != null ? Math.Max(0, _cmbRailStartEnd.SelectedIndex) : 0;
            int rlTop = _cmbRailTopEnd != null ? Math.Max(0, _cmbRailTopEnd.SelectedIndex) : 0;
            bool hasEndExt = railOn && (rlStart > 0 || rlTop > 0);
            bool hasKick = hasGuardrail && (_cmbRailKickMode != null && _cmbRailKickMode.SelectedIndex > 0);
            int spcMode = _cmbRlSpcMode != null ? Math.Max(0, _cmbRlSpcMode.SelectedIndex) : 0;
            bool isTwin = hasGuardrail && (_cmbRlPostStyle != null && _cmbRlPostStyle.SelectedIndex == 1);
            bool botRailOn = hasGuardrail && ((_cmbRlBotRailOn != null && _cmbRlBotRailOn.SelectedIndex == 1) || hasBayBal);
            bool grabOn = hasGuardrail && (_cmbRlGrabOn != null && _cmbRlGrabOn.SelectedIndex == 1);

            SetEnabled("RlTransMode", railOn);
            SetEnabled("RlStartOff", railOn);
            SetEnabled("RlEndOff", railOn);
            SetEnabled("RailLandBack", railOn && (hasMid || hasTop));
            SetEnabled("RailTopSides", railOn && hasTop);
            SetEnabled("RailFlightH", railOn);
            SetEnabled("RailLandH", railOn);
            SetEnabled("RailCorner", railOn);
            SetEnabled("RailBendR", isBentCorner);
            SetEnabled("RailStartEnd", railOn);
            SetEnabled("RailTopEnd", railOn);
            SetEnabled("RailEndExt", hasEndExt);
            SetEnabled("RlEndCaps", railOn);
            SetEnabled("RailAsmMode", railOn);

            SetEnabled("RlPostStyle", hasGuardrail);
            SetEnabled("RlTwinGap", isTwin);
            SetEnabled("RlSpcMode", railOn);
            SetEnabled("RailPostSpc", railOn && spcMode == 0);
            SetEnabled("RlFixCnt", railOn && spcMode == 1);
            SetEnabled("RlEveryNTrd", railOn && spcMode == 2);
            SetEnabled("RlSpcList", railOn && spcMode == 3);

            SetEnabled("RlPostProf", hasGuardrail);
            SetEnabled("RlPostMat", hasGuardrail);
            SetEnabled("RlPostRot", hasGuardrail);
            SetEnabled("RlPostCls", hasGuardrail);
            SetEnabled("RlPostName", hasGuardrail);
            SetEnabled("RlPostPre", hasGuardrail);
            SetEnabled("RlPostNo", hasGuardrail);

            SetEnabled("RlRailMount", hasGuardrail);
            SetEnabled("RailInfill", hasGuardrail);
            SetEnabled("RailMidCnt", hasMidRails);
            SetEnabled("RlMidHList", hasMidRails);
            SetEnabled("RlBotRailOn", hasGuardrail);
            SetEnabled("RlBotClear", botRailOn);
            SetEnabled("RailBalGap", hasBayBal);
            SetEnabled("RlBalPerStp", hasStepBal);
            SetEnabled("RlGrabOn", hasGuardrail);
            SetEnabled("RlGrabProf", grabOn);
            SetEnabled("RlGrabOff", grabOn || (lMode == 2 || rMode == 2));
            SetEnabled("RlGrabZOff", grabOn);
            SetEnabled("RlPanFrmPrf", hasMesh);
            SetEnabled("RlPanMat", hasPanel);
            SetEnabled("RlPanThk", hasPanel);
            SetEnabled("RlPanGap", hasPanel);
            SetEnabled("RlPanCls", hasPanel);

            SetEnabled("RailKickMode", hasGuardrail);
            SetEnabled("RailKickH", hasKick);
            SetEnabled("RailKickThk", hasKick);
            SetEnabled("RailKickGap", hasKick);
            SetEnabled("RlKickCls", hasKick);
            SetEnabled("RlKickName", hasKick);
            SetEnabled("RlKickPre", hasKick);

            SetEnabled("RlTopProf", railOn);
            SetEnabled("RlTopMat", railOn);
            SetEnabled("RlTopRot", railOn);
            SetEnabled("RlTopCls", railOn);
            SetEnabled("RlTopName", railOn);
            SetEnabled("RlTopPre", railOn);
            SetEnabled("RlTopNo", railOn);
            SetEnabled("RlAsmPre", railOn);
            SetEnabled("RlAsmNo", railOn);

            SetEnabled("RlMidProf", hasMidRails || botRailOn);
            SetEnabled("RlMidMat", hasMidRails || botRailOn);
            SetEnabled("RlMidRot", hasMidRails || botRailOn);
            SetEnabled("RlMidCls", hasMidRails || botRailOn);
            SetEnabled("RlMidName", hasMidRails || botRailOn);
            SetEnabled("RlMidPre", hasMidRails || botRailOn);
            SetEnabled("RlMidNo", hasMidRails || botRailOn);

            SetEnabled("RlBalProf", hasAnyBal);
            SetEnabled("RlBalMat", hasAnyBal);
            SetEnabled("RlBalRot", hasAnyBal);
            SetEnabled("RlBalCls", hasAnyBal);
            SetEnabled("RlBalName", hasAnyBal);
            SetEnabled("RlBalPre", hasAnyBal);
            SetEnabled("RlBalNo", hasAnyBal);

            int rlMnt = _cmbRlMountType != null ? Math.Max(0, _cmbRlMountType.SelectedIndex) : 0;
            int rlLMnt = _cmbRlLandMount != null ? Math.Max(0, _cmbRlLandMount.SelectedIndex) : 0;
            bool rlNeedsPlate = hasGuardrail && ((rlMnt != 1 && rlMnt != 5 && rlMnt != 7) || rlLMnt > 1);
            bool rlNeedsDrop = hasGuardrail && (rlMnt == 0 || rlMnt == 3 || rlMnt == 4 || rlMnt == 6);
            bool rlBoltsOn = rlNeedsPlate && (_cmbRlBoltMode != null && _cmbRlBoltMode.SelectedIndex > 0);
            bool rlTopBpOn = hasGuardrail && (rlMnt == 2 || rlLMnt == 2);

            SetEnabled("RlMountType", hasGuardrail);
            SetEnabled("RlLandMount", hasGuardrail);
            SetEnabled("RlBpCover", rlTopBpOn);
            SetEnabled("RlSideOff", hasGuardrail && rlMnt != 3 && rlMnt != 5 && rlMnt != 7);
            SetEnabled("RlPostDrop", rlNeedsDrop);
            SetEnabled("RlPltThk", rlNeedsPlate);
            SetEnabled("RlPltW", rlNeedsPlate);
            SetEnabled("RlPltL", rlNeedsPlate);
            SetEnabled("RlPltMat", rlNeedsPlate);
            SetEnabled("RlPltCls", rlNeedsPlate);
            SetEnabled("RlPltName", rlNeedsPlate);
            SetEnabled("RlPltPre", rlNeedsPlate);
            SetEnabled("RlPltNo", rlNeedsPlate);
            SetEnabled("RlBoltMode", rlNeedsPlate);
            SetEnabled("RlBoltDia", rlBoltsOn);
            SetEnabled("RlBoltX", rlBoltsOn);
            SetEnabled("RlBoltY", rlBoltsOn);
            SetEnabled("RlBoltDel", rlBoltsOn);
        }

        private double FirstRiserAddValue()
        {
            double v;
            return _txtFirstRiserAdd != null && TryParseDouble(_txtFirstRiserAdd.Text, out v) ? v : 0.0;
        }

        private void UpdateRiserHint()
        {
            if (_lblRiserHint == null) return;
            bool autoRiser = (_cmbAutoRiser != null && _cmbAutoRiser.SelectedIndex == 1);
            double z1, z2;
            if (TryGetEffectiveElevations(out z1, out z2) && z2 > z1)
            {
                double rise = z2 - z1;
                int rec = RiserCalculator.RecommendRiserCount(rise - FirstRiserAddValue());
                double hRec = (rise - FirstRiserAddValue()) / rec;
                _lblRiserHint.Text = string.Format(CultureInfo.InvariantCulture, T("HintRecFmt"), rec, hRec);
                if (autoRiser && !_loading)
                {
                    _loading = true;
                    try { _txtRiserCount.Text = rec.ToString(CultureInfo.InvariantCulture); }
                    finally { _loading = false; }
                }

                int nUsed = rec;
                int nParsed;
                if (!autoRiser && TryParseInt(_txtRiserCount.Text, out nParsed) && nParsed >= 2)
                    nUsed = nParsed;

                double hUsed = (rise - FirstRiserAddValue()) / nUsed;
                double going;
                if (!TryParseDouble(_txtGoing.Text, out going) || going <= 1.0) going = 280.0;
                double angleDeg = Math.Atan2(hUsed, going) * 180.0 / Math.PI;
                double blondel = 2.0 * hUsed + going;

                if (_lblSummaryLine1 != null)
                    _lblSummaryLine1.Text = string.Format(CultureInfo.InvariantCulture, T("SumLine1Fmt"), rise, nUsed, hUsed, angleDeg);
                if (_lblFirstRiser != null)
                    _lblFirstRiser.Text = string.Format(CultureInfo.InvariantCulture, T("SumFirstFmt"), hUsed + FirstRiserAddValue());
                if (_lblSummaryLine2 != null)
                {
                    bool ok = blondel >= 600.0 && blondel <= 640.0;
                    _lblSummaryLine2.Text = string.Format(CultureInfo.InvariantCulture, T(ok ? "SumLine2OkFmt" : "SumLine2ChkFmt"), blondel);
                    _lblSummaryLine2.ForeColor = ok ? Color.FromArgb(20, 122, 65) : Color.FromArgb(180, 95, 10);
                }
            }
            else
            {
                _lblRiserHint.Text = autoRiser ? T("HintFromPts") : T("HintBadZ");
                if (_lblSummaryLine1 != null) _lblSummaryLine1.Text = T("SumNoZ");
                if (_lblSummaryLine2 != null) _lblSummaryLine2.Text = "";
            }
        }

        private static bool TryParseDouble(string text, out double val)
        {
            val = 0;
            if (string.IsNullOrEmpty(text) || text.Trim().Length == 0) return false;
            return double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out val);
        }

        private static bool TryParseInt(string text, out int val)
        {
            val = 0;
            if (string.IsNullOrEmpty(text) || text.Trim().Length == 0) return false;
            return int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out val);
        }

        // ---------- Sadece UI bos alanlarini doldur (ASLA SetAttributeValue cagirmaz -> Modify/duzenleme asla bozulmaz!) ----------
        private void FillEmptyControlsUiOnly(TabPage onlyTab)
        {
            var def = UserDefaultsStore.Load(StoreFile);
            bool isBrandNewBlank = onlyTab == null && NothingLoadedYet();
            _loading = true;
            try
            {
                foreach (var kv in _fields)
                {
                    if (onlyTab != null && kv.Value.Tab != onlyTab) continue;
                    string defVal;
                    if (!def.TryGetValue(kv.Key, out defVal)) continue;

                    var tb = kv.Value.Input as TextBox;
                    // Istege bagli listelerde bos = "yok"; baska merdivenin degeri yazilmaz
                    if (tb != null && !BlankInputFiller.IsOptionalList(kv.Key) && (string.IsNullOrEmpty(tb.Text) || tb.Text.Trim().Length == 0))
                    {
                        tb.Text = defVal;
                    }
                    var cb = kv.Value.Input as ComboBox;
                    if (cb != null && (cb.SelectedIndex < 0 || isBrandNewBlank))
                    {
                        int idx;
                        if (!int.TryParse(defVal, out idx) || idx < 0 || idx >= cb.Items.Count) idx = 0;
                        if (idx >= 0 && idx < cb.Items.Count) cb.SelectedIndex = idx;
                    }
                }
            }
            finally
            {
                _loading = false;
            }
        }

        protected static bool IsBlank(TextBox tb) { return tb != null && string.IsNullOrEmpty(tb.Text != null ? tb.Text.Trim() : ""); }

        /// <summary>Yeni kurulum: Tekla butun kutulari bos getirdi; secim kutulari da varsayilana alinir.</summary>
        protected virtual bool NothingLoadedYet() { return IsBlank(_txtStairWidth) && IsBlank(_txtStringerProfile); }

        /// <summary>Tureyen pencerede kullanilmayan alanlari ve sekmeleri kaldirir; Tekla'ya da yazilmazlar.</summary>
        protected void KeepOnly(TabPage[] tabs, string[] drop)
        {
            foreach (string attr in new List<string>(_fields.Keys))
            {
                FieldBinding f = _fields[attr];
                if (Array.IndexOf(tabs, f.Tab) >= 0 && Array.IndexOf(drop, attr) < 0) continue;
                foreach (Control c in new Control[] { f.Input, f.Filter, f.Extra, f.Label }) if (c != null) c.Visible = false;
                _fields.Remove(attr);
            }
            foreach (TabPage t in new List<TabPage>(System.Linq.Enumerable.Cast<TabPage>(_tabs.TabPages)))
                if (Array.IndexOf(tabs, t) < 0) _tabs.TabPages.Remove(t);
        }

        protected void SetRailingSides(int left, int right) { _cmbRlLeftMode.SelectedIndex = left; _cmbRlRightMode.SelectedIndex = right; }

        private void EnsureFiltersChecked()
        {
            foreach (var kv in _fields)
            {
                if (kv.Value.Filter != null)
                {
                    kv.Value.Filter.Checked = true;
#if !TEKLA_19
                    try { SetFilterValue(kv.Key, true); } catch { }
#endif
                }
            }
        }

        /// <summary>
        /// Once tum UI degerlerinin fotografini (snapshot) alir, sonra Tekla AttributeManager'a yazar.
        /// Boylece Tekla CurrencyManager.Refresh() sirasinda baska bir kontrolun eski degerine geri donmesi %100 engellenir.
        /// </summary>
        private void PushAllValuesToManager()
        {
            FillEmptyControlsUiOnly(null); // silinmis kutular modele bos gitmesin
            var textSnap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var comboSnap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var filterSnap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            foreach (var kv in _fields)
            {
                var tb = kv.Value.Input as TextBox;
                if (tb != null) textSnap[kv.Key] = tb.Text != null ? tb.Text.Trim() : "";
                var cb = kv.Value.Input as ComboBox;
                if (cb != null) comboSnap[kv.Key] = cb.SelectedIndex;
                if (kv.Value.Filter != null) filterSnap[kv.Key] = kv.Value.Filter.Checked;
            }

            _loading = true;
            try
            {
                foreach (var kv in _fields)
                {
                    string attr = kv.Key;
                    string sVal;
                    bool allowEmpty = BlankInputFiller.IsOptionalList(attr);
                    if (textSnap.TryGetValue(attr, out sVal) && (sVal.Length > 0 || allowEmpty))
                        SetTypedAttributeValue(kv.Value.Input, attr, sVal);

                    int idx;
                    if (comboSnap.TryGetValue(attr, out idx) && idx >= 0)
                        PushAttr(kv.Value.Input, attr, idx);

                    bool fChecked;
                    if (filterSnap.TryGetValue(attr, out fChecked) && kv.Value.Filter != null)
                    {
                        kv.Value.Filter.Checked = fChecked;
#if !TEKLA_19
                        try { SetFilterValue(attr, fChecked); } catch { }
#endif
                    }
                }

                // Tekla data-binding refresh'i herhangi bir kontrolu oynattiysa snapshot'tan geri yukle
                foreach (var kv in _fields)
                {
                    var tb = kv.Value.Input as TextBox;
                    string sVal;
                    if (tb != null && textSnap.TryGetValue(kv.Key, out sVal) && tb.Text != sVal)
                        tb.Text = sVal;
                    var cb = kv.Value.Input as ComboBox;
                    int idx;
                    if (cb != null && comboSnap.TryGetValue(kv.Key, out idx) && idx >= 0 && idx < cb.Items.Count && cb.SelectedIndex != idx)
                        cb.SelectedIndex = idx;
                }
            }
            finally
            {
                _loading = false;
            }
        }

        private void PushAttr(Control ctrl, string attr, object val)
        {
            try { SetAttributeValue(ctrl, val); } catch { }
            try { SetAttributeValue(attr, val); } catch { }
        }

        private void SetTypedAttributeValue(Control ctrl, string attr, string raw)
        {
            try
            {
                string type = structuresExtender.GetAttributeTypeName(ctrl);
                if (type == "Integer")
                {
                    int iv;
                    if (TryParseInt(raw, out iv)) PushAttr(ctrl, attr, iv);
                }
                else if (type == "Distance" || type == "Double")
                {
                    double dv;
                    if (TryParseDouble(raw, out dv)) PushAttr(ctrl, attr, dv);
                }
                else
                {
                    PushAttr(ctrl, attr, raw);
                }
            }
            catch { }
        }

        private void SaveCurrentAsUserDefaults(bool alsoSaveTeklaStandard)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in _fields)
            {
                var tb = kv.Value.Input as TextBox;
                bool allowEmpty = BlankInputFiller.IsOptionalList(kv.Key);
                if (tb != null && (allowEmpty || !string.IsNullOrEmpty(tb.Text.Trim()))) map[kv.Key] = tb.Text.Trim();
                var cb = kv.Value.Input as ComboBox;
                if (cb != null && cb.SelectedIndex >= 0) map[kv.Key] = cb.SelectedIndex.ToString(CultureInfo.InvariantCulture);
            }
            map["UiLanguage"] = _lang;
            map.Remove("FirstRiserAdd"); // ise ozel: baska merdivene tasinmasin
            UserDefaultsStore.Save(map, StoreFile);
            if (alsoSaveTeklaStandard)
            {
                try { SaveValues("standard"); } catch { }
            }
        }

        protected virtual void UpdateSchematics()
        {
            if (_cmbLayout == null || _cmbStringer == null || _cmbTread == null) return;
            string suf = string.Equals(_lang, "tr", StringComparison.OrdinalIgnoreCase) ? "_tr" : "_en";

            int l = Math.Max(0, _cmbLayout.SelectedIndex);
            string g = l == 0 ? "schematic_geo_straight" : l == 9 ? "schematic_geo_straight_landing" : l <= 2 ? "schematic_geo_90_landing" : l <= 6 ? "schematic_geo_90_winder" : "schematic_geo_180_landing";
            _picGeo.Image = StairImageComboBox.LoadSchematic(g + suf);

            int s = Math.Max(0, _cmbStringer.SelectedIndex);
            string st = s == 0 ? "schematic_stringer_monocoque" : s == 1 ? "schematic_stringer_dualcoque" : "schematic_stringer_plate";
            _picStr.Image = StairImageComboBox.LoadSchematic(st + suf);

            _picEndsCols.Image = StairImageComboBox.LoadSchematic("schematic_ends_columns" + suf);
            _picPlatesBolts.Image = StairImageComboBox.LoadSchematic("schematic_plates_bolts" + suf);

            int d = Math.Max(0, _cmbTread.SelectedIndex);
            _picTrd.Image = StairImageComboBox.LoadSchematic((d == 0 ? "schematic_tread_framed" : "schematic_tread_ubent") + suf);

            Image landImg = StairImageComboBox.LoadSchematic("schematic_landing" + suf);
            _picMidLand.Image = landImg;
            _picTopLand.Image = StairImageComboBox.LoadSchematic("schematic_landing" + suf);
            _picRailing.Image = StairImageComboBox.LoadSchematic("schematic_railing_v2" + suf);
            _picRailPosts.Image = StairImageComboBox.LoadSchematic("schematic_railing_posts" + suf);
            _picRailInfill.Image = StairImageComboBox.LoadSchematic("schematic_railing_infill" + suf);
        }
    }
}
