using System;
using System.Runtime.InteropServices;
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
          <button id=""btnIndentJustify"" label=""تورفتگی و تراز"" imageMso=""AlignJustify"" size=""large"" onAction=""FormatParagraphs""/>
          <button id=""btnCheckIndent"" label=""بررسی قالب‌بندی"" imageMso=""ParagraphDialog"" onAction=""CheckParagraphIndent""/>
        </group>
        <group id=""grpPreferences"" label=""تنظیمات سریع"">
          <button id=""btnToggleTheme"" getLabel=""GetThemeLabel"" getImageMso=""GetThemeImage"" showLabel=""false"" size=""large"" onAction=""ToggleTheme"" screentip=""تغییر پوسته روز و شب"" supertip=""برای جابه‌جایی بین پوسته روشن و تیره کلیک کنید."" />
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
        public void ToggleTheme(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) throw new InvalidOperationException("The add-in is not initialized yet.");
            controller.ToggleTheme();
            _ribbon?.Invalidate();
        }
        public string GetThemeLabel(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            return controller == null ? "حالت شب و روز" : controller.GetThemeRibbonLabel();
        }
        public string GetThemeImage(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            return controller == null ? "Moon" : controller.GetThemeRibbonImage();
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
