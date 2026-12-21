using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;

namespace ApexPost.Api.Security;

internal static class AccountSetup
{
    // Local operator command only. There is no remote registration or role assignment endpoint.
    internal static int Run()
    {
        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine("Run setup in an interactive terminal.");
            return 1;
        }
        Console.WriteLine("Set or replace both local lab passwords. Use distinct disposable passphrases.");
        var admin = ReadConfirmed(BranchAccounts.Admin);
        var courier = ReadConfirmed(BranchAccounts.Courier);
        if (admin == courier)
        {
            Console.Error.WriteLine("Passwords must differ. No changes saved.");
            return 1;
        }

        var hasher = new PasswordHasher<string>();
        var values = new Dictionary<string, string>
        {
            ["BranchLogin:SigningKey"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)),
            ["BranchLogin:AdminHash"] = hasher.HashPassword(BranchAccounts.Admin, admin),
            ["BranchLogin:CourierHash"] = hasher.HashPassword(BranchAccounts.Courier, courier)
        };
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            ArgumentList = { "user-secrets", "set", "--id", "ApexPost-Api-Week4-Mayur" }
        };
        using var child = Process.Start(start) ?? throw new InvalidOperationException("Install the .NET SDK.");
        child.StandardInput.WriteLine(JsonSerializer.Serialize(values));
        child.StandardInput.Close();
        child.WaitForExit();
        if (child.ExitCode == 0) Console.WriteLine("Account hashes saved and account signing key rotated. Restart the development API.");
        return child.ExitCode;
    }

    private static string ReadConfirmed(string username)
    {
        while (true)
        {
            var password = ReadHidden($"Password for {username} (15-256 characters): ");
            if (password.Length is >= 15 and <= 256 && !string.IsNullOrWhiteSpace(password)
                && password == ReadHidden("Confirm password: "))
                return password;
            Console.WriteLine("Check the password length and confirmation.");
        }
    }

    private static string ReadHidden(string prompt)
    {
        Console.Write(prompt);
        var buffer = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace)
            {
                if (buffer.Length > 0) buffer.Length--;
            }
            else if (!char.IsControl(key.KeyChar)) buffer.Append(key.KeyChar);
        }
        Console.WriteLine();
        return buffer.ToString();
    }
}
