using System;
using Microsoft.Office.Core;

namespace PersianProofreader.AddIn
{
    /// <summary>
    /// VSTO ThisAddIn partial implementation. The generated VSTO designer file supplies
    /// the base class, Application, CustomTaskPanes collection and event declarations.
    /// </summary>
    public partial class ThisAddIn
    {
        private ProofreaderAddInController _proofreaderController;

        private void ThisAddIn_Startup(object sender, EventArgs e)
        {
            _proofreaderController = new ProofreaderAddInController(
                this.Application, new VstoTaskPaneHost(this.CustomTaskPanes));
        }

        private void ThisAddIn_Shutdown(object sender, EventArgs e)
        {
            if (_proofreaderController != null)
            {
                _proofreaderController.Dispose();
                _proofreaderController = null;
            }
        }

        protected override IRibbonExtensibility CreateRibbonExtensibilityObject()
        {
            // Ribbon can be requested before Startup; resolve the controller lazily.
            return new ProofreaderRibbon(() => _proofreaderController);
        }

        private void InternalStartup()
        {
            this.Startup += ThisAddIn_Startup;
            this.Shutdown += ThisAddIn_Shutdown;
        }
    }
}
