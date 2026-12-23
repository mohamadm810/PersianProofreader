using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Office = Microsoft.Office.Core;

namespace PersianProofreader.AddIn
{
    /// <summary>Office Ribbon XML adapter. Wire GetCustomUI and Ribbon_Load from ThisAddIn.</summary>
    [ComVisible(true)]
    public sealed class ProofreaderRibbon : Office.IRibbonExtensibility
    {
        private readonly Func<ProofreaderAddInController> _controllerProvider;
        private Office.IRibbonUI _ribbon;

        public ProofreaderRibbon(Func<ProofreaderAddInController> controllerProvider)
        {
            _controllerProvider = controllerProvider ?? throw new ArgumentNullException(nameof(controllerProvider));
        }

        public string GetCustomUI(string ribbonId)
        {
            return @"<customUI xmlns=""http://schemas.microsoft.com/office/2009/07/customui"" onLoad=""Ribbon_Load"">
  <ribbon>
    <tabs>
      <tab id=""tabNevisa"" label=""نویسا"">
        <group id=""grpProofreader"" label=""نویسا"">
          <button id=""btnToggleProofreader"" label=""بازبینی متن"" imageMso=""SpellingAndGrammar"" size=""large"" onAction=""TogglePane"" screentip=""نمایش ابزار بازبینی فارسی""/>
        </group>
        <group id=""grpParagraphFormat"" label=""قالب‌بندی متن"">
          <menu id=""menuParagraph"" label=""پاراگراف"" imageMso=""ParagraphDialog"" size=""large"" screentip=""ابزارهای تورفتگی و تراز پاراگراف"">
            <button id=""btnIndent"" label=""تورفتگی و تراز"" imageMso=""IncreaseIndent"" onAction=""FormatParagraphs""/>
            <button id=""btnJustify"" label=""تراز دوطرفه"" imageMso=""AlignJustify"" onAction=""JustifyParagraphs""/>
            <button id=""btnCheckIndent"" label=""بررسی تورفتگی"" imageMso=""DecreaseIndent"" onAction=""CheckParagraphIndent""/>
          </menu>
        </group>
        <group id=""grpPreferences"" label=""تنظیمات"">
          <button id=""btnSettings"" label=""تنظیمات"" imageMso=""ControlProperties"" size=""large"" onAction=""ShowSettings""/>
        </group>
        <group id=""grpAbout"" label=""درباره و مجوز"">
          <button id=""btnAboutLicense"" label=""درباره نویسا"" imageMso=""Info"" onAction=""ShowAboutLicense"" screentip=""اطلاعات نسخه و مجوزهای نرم‌افزار""/>
        </group>
      </tab>
    </tabs>
  </ribbon>
</customUI>";
        }

        public void ShowSettings(Office.IRibbonControl control)
        {
            var controller = _controllerProvider();
            if (controller == null) { ShowNotReady(); return; }
            controller.ShowSettings();
        }

        public void Ribbon_Load(Office.IRibbonUI ribbonUi) { _ribbon = ribbonUi; }
        public void TogglePane(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) { ShowNotReady(); return; }
            controller.Toggle();
        }
        public void FormatParagraphs(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) { ShowNotReady(); return; }
            controller.ApplyParagraphFormatting();
        }
        public void JustifyParagraphs(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) { ShowNotReady(); return; }
            controller.ApplyParagraphJustification();
        }
        public string GetThemeLabel(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            return controller == null ? "پوسته شب و روز" : controller.GetThemeRibbonLabel();
        }
        public void ToggleTheme(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) { ShowNotReady(); return; }
            controller.ToggleTheme();
            _ribbon?.Invalidate();
        }
        public void CheckParagraphIndent(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) { ShowNotReady(); return; }
            controller.CheckParagraphIndent();
        }
        public void ShowAboutLicense(Office.IRibbonControl control)
        {
            const string notice = "نویسا (Nevisa)؛ دستیار نگارش فارسی برای Microsoft Word\r\n\r\n" +
                "این نرم‌افزار تحت مجوز GNU General Public License نسخه ۳ (GPL-3.0-only) منتشر می‌شود.\r\n" +
                "شما مجاز به استفاده، مطالعه، تغییر و بازتوزیع آن مطابق شرایط این مجوز هستید.\r\n\r\n" +
                "این نرم‌افزار بدون هیچ‌گونه ضمانت، از جمله ضمانت قابلیت فروش یا تناسب برای هدف خاص، ارائه می‌شود.\r\n\r\n" +
                "متن کامل مجوز: فایل LICENSE در پوشه نصب افزونه\r\n" +
                "مجوزها و انتساب وابستگی‌ها: فایل LICENSES.md و پوشه data\r\n" +
                "کد منبع متناظر نسخه توزیعی نیز همراه بسته آفلاین ارائه می‌شود.";
            MessageBox.Show(notice, "درباره نویسا و مجوز نرم‌افزار", MessageBoxButtons.OK, MessageBoxIcon.Information,
                MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        private static void ShowNotReady()
        {
            MessageBox.Show("افزونه نویسا هنوز آماده نیست. کمی بعد دوباره تلاش کنید.", "نویسا",
                MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        public void RefreshRibbon() { _ribbon?.Invalidate(); }
    }
}
