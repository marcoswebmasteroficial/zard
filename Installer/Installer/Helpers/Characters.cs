using System.Globalization;
using System.Text;


namespace Installer.Helpers
{
    public static class Characters
    {

        public static string RemoveAccentsAndSpecial(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

 
            string normalizedString = text.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new();

            foreach (char c in normalizedString)
            {
                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);


                if (category != UnicodeCategory.NonSpacingMark)
                {
                    if (char.IsLetterOrDigit(c) || c == ' ')
                    {
                        sb.Append(c);
                    }
                }
            }

            return sb.ToString().Normalize(NormalizationForm.FormC).Trim();
        }
    }
}
