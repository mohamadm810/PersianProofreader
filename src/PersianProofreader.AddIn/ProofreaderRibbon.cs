using System;
using System.Runtime.InteropServices;
using Office = Microsoft.Office.Core;

namespace PersianProofreader.AddIn
{
    /// <summary>Office Ribbon XML adapter. Wire GetCustomUI and Ribbon_Load from ThisAddIn.</summary>
    [ComVisible(true)]
    public sealed class ProofreaderRibbon : Office.IRibbonExtensibility
    {
        private readonly ProofreaderAddInController _controller;
        private Office.IRibbonUI _ribbon;

        public ProofreaderRibbon(ProofreaderAddInController controller)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
        }

        public string GetCustomUI(string ribbonId)
        {
            return @"<customUI xmlns=""http://schemas.microsoft.com/office/2009/07/customui"" onLoad=""Ribbon_Load"">
  <ribbon>
    <tabs>
      <tab id=""tabPersianProofreader"" label=""ویراستار فارسی"">
        <group id=""grpProofreader"" label=""بازبینی متن"">
          <button id=""btnToggleProofreader"" label=""نمایش ویراستار"" size=""large"" onAction=""TogglePane""/>
        </group>
      </tab>
    </tabs>
  </ribbon>
</customUI>";
        }

        public void Ribbon_Load(Office.IRibbonUI ribbonUi) { _ribbon = ribbonUi; }
        public void TogglePane(Office.IRibbonControl control) { _controller.Toggle(); }
        public void RefreshRibbon() { _ribbon?.Invalidate(); }
    }
}
