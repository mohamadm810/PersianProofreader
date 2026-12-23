using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using PersianProofreader.Core.Utilities;

namespace PersianProofreader.AddIn
{
    internal sealed class PersianUtilitiesDialog : Form
    {
        private readonly TextBox _persianDate;
        private readonly TextBox _gregorianDate;
        private readonly TextBox _integer;
        private readonly Label _persianDateResult;
        private readonly Label _gregorianDateResult;
        private readonly Label _integerResult;

        public PersianUtilitiesDialog()
        {
            Text = "ابزارهای تاریخ و عدد نویسا";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            ClientSize = new Size(520, 500);
            Font = new Font("Tahoma", 9F);
            BackColor = Color.FromArgb(247, 249, 252);

            var title = new Label
            {
                Text = "تبدیل تاریخ و عدد — کاملاً آفلاین",
                Left = 18, Top = 12, Width = 484, Height = 30,
                Font = new Font("Tahoma", 11F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(28, 54, 78)
            };
            Controls.Add(title);

            var persianLabel = MakeLabel("تاریخ شمسی (سال/ماه/روز)", 18, 54);
            _persianDate = MakeInput("۱۴۰۳/۰۱/۰۱", 18, 80);
            var toGregorian = MakeButton("تبدیل به میلادی", 365, 80);
            _persianDateResult = MakeResult(18, 116);
            toGregorian.Click += (sender, args) =>
            {
                try
                {
                    DateTime date = PersianCalendarConverter.ToGregorianDate(_persianDate.Text);
                    _persianDateResult.Text = "میلادی: " + date.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
                }
                catch (Exception ex) when (ex is ArgumentException || ex is ArgumentOutOfRangeException || ex is FormatException)
                {
                    _persianDateResult.Text = "تاریخ شمسی معتبر نیست؛ قالب سال/ماه/روز را وارد کنید.";
                }
            };
            Controls.AddRange(new Control[] { persianLabel, _persianDate, toGregorian, _persianDateResult });

            var gregorianLabel = MakeLabel("تاریخ میلادی (سال/ماه/روز)", 18, 154);
            _gregorianDate = MakeInput("2024/03/20", 18, 180);
            var toPersian = MakeButton("تبدیل به شمسی", 365, 180);
            _gregorianDateResult = MakeResult(18, 216);
            toPersian.Click += (sender, args) =>
            {
                string normalized = PersianCalendarConverter.ToLatinDigits(_gregorianDate.Text.Trim());
                if (DateTime.TryParseExact(normalized,
                    new[] { "yyyy/MM/dd", "yyyy-M-d", "yyyy-M-dd", "yyyy/MM/d" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                    _gregorianDateResult.Text = "شمسی: " + PersianCalendarConverter.ToPersianDate(date);
                else
                    _gregorianDateResult.Text = "تاریخ میلادی معتبر نیست؛ قالب سال/ماه/روز را وارد کنید.";
            };
            Controls.AddRange(new Control[] { gregorianLabel, _gregorianDate, toPersian, _gregorianDateResult });

            var integerLabel = MakeLabel("عدد صحیح برای تبدیل به حروف", 18, 254);
            _integer = MakeInput("۱۲۳۴۵۶", 18, 280);
            var toWords = MakeButton("تبدیل به حروف", 365, 280);
            _integerResult = MakeResult(18, 316);
            toWords.Click += (sender, args) =>
            {
                string normalized = PersianCalendarConverter.ToLatinDigits(_integer.Text.Trim());
                if (long.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value))
                    _integerResult.Text = PersianNumberWords.Convert(value);
                else
                    _integerResult.Text = "عدد صحیح معتبر در بازهٔ ۶۴ بیتی وارد کنید.";
            };
            Controls.AddRange(new Control[] { integerLabel, _integer, toWords, _integerResult });

            var pinglishLabel = MakeLabel("تبدیل فینگلیش به فارسی (پیشنهاد اولیه؛ نیازمند بازبینی)", 18, 360);
            var pinglishInput = MakeInput("salam, chetori?", 18, 386);
            var convertPinglish = MakeButton("تبدیل", 365, 386);
            var pinglishResult = MakeResult(18, 422);
            pinglishResult.Height = 54;
            pinglishResult.AutoEllipsis = false;
            pinglishResult.MaximumSize = new Size(484, 54);
            convertPinglish.Click += (sender, args) =>
            {
                try { pinglishResult.Text = PinglishConverter.Convert(pinglishInput.Text); }
                catch (Exception ex) { pinglishResult.Text = "تبدیل انجام نشد: " + ex.Message; }
            };
            Controls.AddRange(new Control[] { pinglishLabel, pinglishInput, convertPinglish, pinglishResult });
        }

        private static Label MakeLabel(string text, int left, int top)
        {
            return new Label { Text = text, Left = left, Top = top, Width = 484, Height = 22,
                TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.FromArgb(48, 65, 83) };
        }

        private static TextBox MakeInput(string value, int left, int top)
        {
            return new TextBox { Text = value, Left = left, Top = top, Width = 335, Height = 26,
                RightToLeft = RightToLeft.Yes, BorderStyle = BorderStyle.FixedSingle };
        }

        private static Button MakeButton(string text, int left, int top)
        {
            return new Button { Text = text, Left = left, Top = top, Width = 137, Height = 28,
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(14, 116, 144), ForeColor = Color.White };
        }

        private static Label MakeResult(int left, int top)
        {
            return new Label { Text = string.Empty, Left = left, Top = top, Width = 484, Height = 26,
                TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.FromArgb(14, 95, 112),
                AutoEllipsis = true };
        }
    }
}
