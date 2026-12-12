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
      <tab id=""tabPersianProofreader"" label=""ویراستار فارسی"" insertAfterMso=""TabReview"">
        <group id=""grpProofreader"" label=""بازبینی نگارش"">
          <button id=""btnToggleProofreader"" label=""بازبینی متن"" imageMso=""SpellingAndGrammar"" size=""large"" onAction=""TogglePane"" screentip=""نمایش ابزار بازبینی فارسی""/>
        </group>
        <group id=""grpParagraphFormat"" label=""قالب‌بندی پاراگراف"">
          <button id=""btnIndent"" label=""تنظیم تورفتگی"" imageMso=""IncreaseIndent"" size=""large"" onAction=""FormatParagraphs""/>
          <button id=""btnJustify"" label=""تراز دوطرفه"" imageMso=""AlignJustify"" size=""large"" onAction=""JustifyParagraphs""/>
          <button id=""btnCheckIndent"" label=""بررسی تورفتگی"" imageMso=""ParagraphDialog"" onAction=""CheckParagraphIndent""/>
        </group>
        <group id=""grpPreferences"" label=""تنظیمات سریع"">
          <button id=""btnToggleTheme"" label=""پوسته شب و روز"" imageMso=""Sun"" showLabel=""false"" size=""large"" onAction=""ToggleTheme"" screentip=""تغییر پوسته شب و روز"" supertip=""برای جابه‌جایی بین پوسته روشن و تیره کلیک کنید."" />
        </group>
        <group id=""grpLegal"" label=""درباره برنامه"">
          <button id=""btnLegalNotice"" label=""مجوزها و حقوق مؤلفان"" imageMso=""Info"" onAction=""ShowLegalNotice"" screentip=""نمایش مجوزها و حقوق مؤلفان"" />
        </group>
      </tab>
    </tabs>
  </ribbon>
</customUI>";
        }

        public void Ribbon_Load(Office.IRibbonUI ribbonUi) { _ribbon = ribbonUi; }
        public void ShowLegalNotice(Office.IRibbonControl control)
        {
            MessageBox.Show(
                "ویراستار فارسی با مجوز GNU GPL نسخه ۳ منتشر می‌شود.\n\nاین نرم‌افزار بدون هیچ‌گونه ضمانت، از جمله ضمانت قابلیت فروش یا تناسب برای هدف خاص، ارائه می‌شود. شما مجاز به استفاده، مطالعه، تغییر و بازتوزیع آن مطابق شرایط GPLv3 هستید.\n\nمتن کامل مجوز در فایل LICENSE و فهرست منابع و حقوق مؤلفان در فایل THIRD-PARTY-NOTICES.md کنار فایل‌های برنامه قرار دارد.\n\nبخشی از موتور استانداردسازی نویسه از پروژه Virastyar، اثر Omid Kashefi، Sina Iravanian و Mehrdad Senobari، استفاده می‌کند.",
                "مجوزها و حقوق مؤلفان", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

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
        public void RefreshRibbon() { _ribbon?.Invalidate(); }
    }
}
