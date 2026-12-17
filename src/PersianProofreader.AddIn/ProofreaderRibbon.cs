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
            // Keep the markup deliberately conservative: one static label per control and
            // well-known Office imageMso identifiers. A RibbonX schema error can suppress
            // the entire custom tab while leaving the COM add-in checked in Word.
            return @"<customUI xmlns=""http://schemas.microsoft.com/office/2009/07/customui"" onLoad=""Ribbon_Load"">
  <ribbon>
    <tabs>
      <tab id=""tabNevisa"" label=""نویسا"" insertAfterMso=""TabReview"">
        <group id=""grpProofreader"" label=""ابزارهای نویسا"">
          <button id=""btnToggleProofreader"" label=""پنل نویسا"" imageMso=""SpellingAndGrammar"" size=""large"" onAction=""TogglePane"" screentip=""نمایش ابزار بازبینی فارسی""/>
        </group>
        <group id=""grpParagraphFormat"" label=""قالب‌بندی متن"">
          <button id=""btnIndent"" label=""تنظیم تورفتگی"" imageMso=""IncreaseIndent"" size=""large"" onAction=""FormatParagraphs""/>
          <button id=""btnJustify"" label=""تراز دوطرفه"" imageMso=""AlignJustify"" size=""large"" onAction=""JustifyParagraphs""/>
          <button id=""btnCheckIndent"" label=""بررسی تورفتگی"" imageMso=""ParagraphDialog"" onAction=""CheckParagraphIndent""/>
        </group>
        <group id=""grpPreferences"" label=""ظاهر"">
          <button id=""btnToggleTheme"" label=""پوسته شب و روز"" imageMso=""HappyFace"" showLabel=""true"" size=""large"" onAction=""ToggleTheme"" screentip=""تغییر پوسته شب و روز"" supertip=""برای جابه‌جایی بین پوسته روشن و تیره کلیک کنید."" />
        </group>
        <group id=""grpAbout"" label=""درباره نویسا"">
          <button id=""btnAboutLicense"" label=""درباره ویراستار"" imageMso=""Info"" onAction=""ShowAboutLicense"" screentip=""اطلاعات نسخه و مجوزهای نرم‌افزار""/>
        </group>
      </tab>
    </tabs>
  </ribbon>
</customUI>";
        }

        public void Ribbon_Load(Office.IRibbonUI ribbonUi) { _ribbon = ribbonUi; }
        public void TogglePane(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) throw new InvalidOperationException("The add-in is not initialized yet.");
            controller.Toggle();
        }
        public void FormatParagraphs(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) throw new InvalidOperationException("The add-in is not initialized yet.");
            controller.ApplyParagraphFormatting();
        }
        public void JustifyParagraphs(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) throw new InvalidOperationException("The add-in is not initialized yet.");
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
            if (controller == null) throw new InvalidOperationException("The add-in is not initialized yet.");
            controller.ToggleTheme();
            _ribbon?.Invalidate();
        }
        public void CheckParagraphIndent(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) throw new InvalidOperationException("The add-in is not initialized yet.");
            controller.CheckParagraphIndent();
        }
        public void ShowAboutLicense(Office.IRibbonControl control)
        {
            const string notice = "نویسا | NEVISA — دستیار هوشمند نگارش فارسی\r\n\r\n" +
                "این نرم‌افزار تحت مجوز GNU General Public License نسخه ۳ (GPL-3.0-only) منتشر می‌شود.\r\n" +
                "شما مجاز به استفاده، مطالعه، تغییر و بازتوزیع آن مطابق شرایط این مجوز هستید.\r\n\r\n" +
                "این نرم‌افزار بدون هیچ‌گونه ضمانت، از جمله ضمانت قابلیت فروش یا تناسب برای هدف خاص، ارائه می‌شود.\r\n\r\n" +
                "متن کامل مجوز: فایل LICENSE در پوشه نصب افزونه\r\n" +
                "مجوزها و انتساب وابستگی‌ها: فایل LICENSES.md و پوشه data\r\n" +
                "کد منبع متناظر نسخه توزیعی نیز همراه بسته آفلاین ارائه می‌شود.";
            MessageBox.Show(notice, "درباره نویسا | NEVISA", MessageBoxButtons.OK, MessageBoxIcon.Information,
                MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        public void RefreshRibbon() { _ribbon?.Invalidate(); }
    }
}
