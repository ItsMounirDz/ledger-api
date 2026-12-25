
namespace LedgerAPI.Services
{
    public class CurrencyService
    {
        public static string FormatCurrency(decimal amount)
        {
            string symbol = SettingsService.GetSetting("currency", "$");
            string number = Math.Abs(amount).ToString("N2");
            string sign = amount < 0 ? "-" : "";

            bool isPrefix = symbol.All(c => !char.IsLetter(c));
            // your dropdown options: $ € → prefix; DA د.ج → suffix
            return isPrefix
                ? $"{sign}{symbol}{number}"
                : $"{sign}{number} {symbol}";
        }
    }
}
