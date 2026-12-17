using System.Text.RegularExpressions;
using AutoResync.domain.Exceptions;

namespace AutoResync.api.Helpers;

/// <summary>
/// Normalizes mobile/contact phone numbers to E.164 format with Philippines (+63) as default country.
/// Examples: "09171234567" -> "+639171234567", "917-123-4567" -> "+639171234567", "+63 917 123 4567" -> "+639171234567".
/// </summary>
public static partial class PhoneNormalizer
{
    [GeneratedRegex(@"[^\d+]")]
    private static partial Regex NonPhoneCharsRegex();

    [GeneratedRegex(@"^\+[1-9]\d{7,14}$")]
    private static partial Regex E164Regex();

    public static string NormalizeE164(string? raw, string defaultCountryDialCode = "+63")
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var cleaned = NonPhoneCharsRegex().Replace(raw.Trim(), string.Empty);

        // If already starts with '+', keep country code and strip any extra '+' or leading trunk '0' after +63
        if (cleaned.StartsWith('+'))
        {
            var digits = "+" + cleaned.TrimStart('+').Replace("+", string.Empty);
            if (digits.StartsWith("+630") && digits.Length == 14)
            {
                digits = "+63" + digits[4..];
            }

            if (!E164Regex().IsMatch(digits))
            {
                throw new DomainException("Invalid phone number format. Use E.164 format (e.g. +639171234567).");
            }

            return digits;
        }

        // Remove any '+' that might appear mid-string
        var onlyDigits = cleaned.Replace("+", string.Empty);

        // PH local formats: 09171234567 (11 digits) or 9171234567 (10 digits) or 639171234567 (12 digits)
        if (defaultCountryDialCode == "+63")
        {
            if (onlyDigits.StartsWith("630") && onlyDigits.Length == 13)
            {
                onlyDigits = "63" + onlyDigits[3..];
            }

            if (onlyDigits.StartsWith("63") && onlyDigits.Length == 12)
            {
                return "+" + onlyDigits;
            }

            if (onlyDigits.StartsWith('0') && onlyDigits.Length >= 9 && onlyDigits.Length <= 11)
            {
                return "+63" + onlyDigits[1..];
            }

            if (onlyDigits.Length >= 8 && onlyDigits.Length <= 10)
            {
                return "+63" + onlyDigits;
            }
        }

        var candidate = defaultCountryDialCode + onlyDigits.TrimStart('0');
        if (!E164Regex().IsMatch(candidate))
        {
            throw new DomainException("Invalid phone number. Please enter a valid mobile number (e.g. +63 917 123 4567).");
        }

        return candidate;
    }
}
