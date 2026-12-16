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
            AddInDiagnostics.Write("VSTO_STARTUP_ENTERED");
            try
            {
                _proofreaderController = new ProofreaderAddInController(
                    this.Application, new VstoTaskPaneHost(this.CustomTaskPanes));
                AddInDiagnostics.Write("TASK_PANE_INITIALIZED");
            }
            catch (Exception exception)
            {
                // A task-pane/UI initialization failure must not tear down the whole
                // VSTO add-in and suppress its Ribbon. Keep the Ribbon available and
                // preserve the full exception locally for diagnosis.
                AddInDiagnostics.ShowInitializationFailure(exception);
                _proofreaderController = null;
            }
        }

        private void ThisAddIn_Shutdown(object sender, EventArgs e)
        {
            AddInDiagnostics.Write("VSTO_SHUTDOWN_ENTERED");
            if (_proofreaderController != null)
            {
                try { _proofreaderController.Dispose(); }
                catch (Exception exception) { AddInDiagnostics.Write("SHUTDOWN_DISPOSE_FAILED", exception); }
                finally { _proofreaderController = null; }
            }
        }

        protected override IRibbonExtensibility CreateRibbonExtensibilityObject()
        {
            // This entry is called by Office when it requests the Ribbon XML.
            AddInDiagnostics.Write("RIBBON_EXTENSIBILITY_REQUESTED");
            return new ProofreaderRibbon(() => _proofreaderController);
        }

        private void InternalStartup()
        {
            AddInDiagnostics.Write("VSTO_EVENT_WIRING");
            this.Startup += ThisAddIn_Startup;
            this.Shutdown += ThisAddIn_Shutdown;
        }
    }
}
