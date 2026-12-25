using System;
using System.Windows.Forms;

namespace PersianProofreader.AddIn
{
    /// <summary>
    /// A status label that raises an accessibility notification whenever its text
    /// changes, allowing screen readers to announce analysis and correction results.
    /// </summary>
    internal sealed class AccessibleStatusLabel : Label
    {
        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (IsHandleCreated && !IsDisposed)
                AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
        }
    }
}
