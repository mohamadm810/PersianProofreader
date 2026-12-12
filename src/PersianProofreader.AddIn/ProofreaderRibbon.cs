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
      <tab id=""tabPersianProofreader"" label=""ویراستار فارسی"">
        <group id=""grpProofreader"" label=""بازبینی متن"">
          <button id=""btnToggleProofreader"" label=""نمایش ویراستار"" imageMso=""ProofingTools"" size=""large"" onAction=""TogglePane""/>
        </group>
        <group id=""grpParagraphFormat"" label=""قالب‌بندی پاراگراف"">
          <button id=""btnIndentJustify"" label=""تورفتگی و تراز دوطرفه"" imageMso=""IndentIncrease"" size=""large"" onAction=""FormatParagraphs""/>
          <button id=""btnCheckIndent"" label=""بررسی تورفتگی"" imageMso=""ParagraphDialog"" onAction=""CheckParagraphIndent""/>
        </group>
        <group id=""grpAppearance"" label=""ظاهر و پوسته"">
          <button id=""btnAppearance"" label=""تنظیمات ظاهر"" imageMso=""ThemeColors"" size=""large"" onAction=""AppearanceSettings""/>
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
        public void AppearanceSettings(Office.IRibbonControl control)
        {
            ProofreaderAddInController controller = _controllerProvider();
            if (controller == null) throw new InvalidOperationException("The add-in is not initialized yet.");
            controller.ShowAppearanceSettings();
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
