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
      <tab idMso=""TabHome"">
        <group id=""grpProofreader"" label=""بازبینی نگارش"">
          <button id=""btnToggleProofreader"" label=""بازبینی متن"" imageMso=""SpellingAndGrammar"" size=""large"" onAction=""TogglePane"" screentip=""نمایش ابزار بازبینی فارسی""/>
        </group>
        <group id=""grpParagraphFormat"" label=""قالب‌بندی پاراگراف"">
          <button id=""btnIndent"" label=""تنظیم تورفتگی"" imageMso=""IncreaseIndent"" size=""large"" onAction=""FormatParagraphs""/>
          <button id=""btnJustify"" label=""تراز دوطرفه"" imageMso=""AlignJustify"" size=""large"" onAction=""JustifyParagraphs""/>
          <button id=""btnCheckIndent"" label=""بررسی تورفتگی"" imageMso=""ParagraphDialog"" size=""large"" onAction=""CheckParagraphIndent""/>
        </group>
        <group id=""grpPreferences"" label=""تنظیمات سریع"">
          <button id=""btnToggleTheme"" imageMso=""Sun"" getLabel=""GetThemeLabel"" showLabel=""true"" size=""large"" onAction=""ToggleTheme"" screentip=""تغییر پوسته شب و روز"" supertip=""برای جابه‌جایی بین پوسته روشن و تیره کلیک کنید."" />
        </group>
        <group id=""grpAbout"" label=""درباره و مجوز"">
          <button id=""btnAboutLicense"" label=""درباره و مجوز"" imageMso=""Info"" size=""large"" onAction=""ShowAboutLicense"" screentip=""اطلاعات نسخه و مجوزهای نرم‌افزار""/>
        </group>
      </tab>
    </tabs>
  </ribbon>
</customUI>";
        }

        private ProofreaderAddInController Ctl()
        {
            try
            {
                return _controllerProvider();
            }
            catch
            {
                // Office may request or invoke Ribbon callbacks before Startup completes.
                return null;
            }
        }

        private static void ShowError(Exception ex)
        {
            string detail = ex == null ? string.Empty : ex.Message;
            string message = string.IsNullOrWhiteSpace(detail)
                ? "اجرای این فرمان ممکن نشد. لطفاً دوباره تلاش کنید."
                : "اجرای این فرمان با خطا روبه‌رو شد:\r\n" + detail;

            MessageBox.Show(message, "نویسا", MessageBoxButtons.OK, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        public void Ribbon_Load(Office.IRibbonUI ribbonUi)
        {
            _ribbon = ribbonUi;
        }

        public void TogglePane(Office.IRibbonControl control)
        {
            try
            {
                var controller = Ctl();
                if (controller == null) return;
                controller.Toggle();
            }
            catch (Exception ex) { ShowError(ex); }
        }

        public void FormatParagraphs(Office.IRibbonControl control)
        {
            try
            {
                var controller = Ctl();
                if (controller == null) return;
                controller.ApplyParagraphFormatting();
            }
            catch (Exception ex) { ShowError(ex); }
        }

        public void JustifyParagraphs(Office.IRibbonControl control)
        {
            try
            {
                var controller = Ctl();
                if (controller == null) return;
                controller.ApplyParagraphJustification();
            }
            catch (Exception ex) { ShowError(ex); }
        }

        public string GetThemeLabel(Office.IRibbonControl control)
        {
            try
            {
                var controller = Ctl();
                return controller == null ? "تغییر پوسته" : controller.GetThemeRibbonLabel();
            }
            catch
            {
                // A label callback must never interrupt Ribbon rendering.
                return "تغییر پوسته";
            }
        }

        public void ToggleTheme(Office.IRibbonControl control)
        {
            try
            {
                var controller = Ctl();
                if (controller == null) return;
                controller.ToggleTheme();
                _ribbon?.Invalidate();
            }
            catch (Exception ex) { ShowError(ex); }
        }

        public void CheckParagraphIndent(Office.IRibbonControl control)
        {
            try
            {
                var controller = Ctl();
                if (controller == null) return;
                controller.CheckParagraphIndent();
            }
            catch (Exception ex) { ShowError(ex); }
        }

        public void ShowAboutLicense(Office.IRibbonControl control)
        {
            try
            {
                const string notice = "نویسا برای Microsoft Word\r\n\r\n" +
                    "این نرم‌افزار تحت مجوز GNU General Public License نسخه ۳ (GPL-3.0-only) منتشر می‌شود.\r\n" +
                    "شما مجاز به استفاده، مطالعه، تغییر و بازتوزیع آن مطابق شرایط این مجوز هستید.\r\n\r\n" +
                    "این نرم‌افزار بدون هیچ‌گونه ضمانت، از جمله ضمانت قابلیت فروش یا تناسب برای هدف خاص، ارائه می‌شود.\r\n\r\n" +
                    "متن کامل مجوز: فایل LICENSE در پوشه نصب افزونه\r\n" +
                    "مجوزها و انتساب وابستگی‌ها: فایل LICENSES.md و پوشه data\r\n" +
                    "کد منبع متناظر نسخه توزیعی نیز همراه بسته آفلاین ارائه می‌شود.";
                MessageBox.Show(notice, "درباره نویسا و مجوز نرم‌افزار", MessageBoxButtons.OK, MessageBoxIcon.Information,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            }
            catch (Exception ex) { ShowError(ex); }
        }

        public void RefreshRibbon()
        {
            try { _ribbon?.Invalidate(); }
            catch (Exception ex) { ShowError(ex); }
        }
    }
}