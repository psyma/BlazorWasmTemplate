namespace BlazorWasmTemplate;

public static class Utils
{
    private static readonly Random Random = new();
    
    public static string GenerateRandomPassword(int length)
    {
        const string lowercaseLetters = "abcdefghijklmnopqrstuvwxyz";
        const string uppercaseLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string numericCharacters = "0123456789";
        const string specialCharacters = "!@#$%^&*()-_=+[]{};:',.<>?~";

        const string allCharacters = lowercaseLetters + uppercaseLetters + numericCharacters + specialCharacters;

        var password = new char[length];

        password[0] = uppercaseLetters[Random.Next(uppercaseLetters.Length)];
        password[1] = lowercaseLetters[Random.Next(lowercaseLetters.Length)];
        password[2] = numericCharacters[Random.Next(numericCharacters.Length)];
        password[3] = specialCharacters[Random.Next(specialCharacters.Length)];

        for (var i = 4; i < length; i++)
        {
            password[i] = allCharacters[Random.Next(allCharacters.Length)];
        }

        password = password.OrderBy(c => Random.Next()).ToArray();

        return new string(password);
    }
}