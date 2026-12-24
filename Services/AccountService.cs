using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using MvcProjem.Models;
using System.Text.Json;

namespace MvcProjem.Services;

public sealed class AccountService
{
    private readonly object gate = new();
    private readonly Dictionary<string, CustomerAccount> accounts = new(StringComparer.OrdinalIgnoreCase);
    private readonly PasswordHasher<CustomerAccount> passwordHasher = new();
    private readonly Dictionary<string, AdminAccount> administrators = new(StringComparer.OrdinalIgnoreCase);
    private readonly PasswordHasher<AdminAccount> adminPasswordHasher = new();
    private readonly string accountsFile;
    private readonly string administratorsFile;

    public AccountService(IWebHostEnvironment environment)
    {
        accountsFile = Path.Combine(environment.ContentRootPath, "App_Data", "accounts.json");
        administratorsFile = Path.Combine(environment.ContentRootPath, "App_Data", "admin-accounts.json");
        if (File.Exists(accountsFile))
        {
            foreach (var account in JsonSerializer.Deserialize<List<CustomerAccount>>(File.ReadAllText(accountsFile)) ?? [])
                accounts[account.Email] = account;
        }
        if (File.Exists(administratorsFile))
        {
            foreach (var administrator in JsonSerializer.Deserialize<List<AdminAccount>>(File.ReadAllText(administratorsFile)) ?? [])
                administrators[administrator.Username] = administrator;
        }
    }

    public bool Register(string email, string fullName, string password)
    {
        var account = new CustomerAccount(email.Trim(), fullName.Trim());
        account.PasswordHash = passwordHasher.HashPassword(account, password);
        lock (gate)
        {
            if (accounts.ContainsKey(account.Email))
                return false;
            accounts.Add(account.Email, account);
            try
            {
                var directory = Path.GetDirectoryName(accountsFile)!;
                Directory.CreateDirectory(directory);
                var temporaryFile = accountsFile + ".tmp";
                File.WriteAllText(temporaryFile, JsonSerializer.Serialize(accounts.Values));
                File.Move(temporaryFile, accountsFile, true);
            }
            catch
            {
                accounts.Remove(account.Email);
                throw;
            }
            return true;
        }
    }

    public CustomerAccount? Validate(string email, string password)
    {
        lock (gate)
        {
            if (!accounts.TryGetValue(email.Trim(), out var account))
                return null;
            return passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password) ==
                   PasswordVerificationResult.Failed ? null : account;
        }
    }

    public IReadOnlyList<CustomerSummary> GetCustomers()
    {
        lock (gate)
            return accounts.Values.OrderBy(account => account.FullName)
                .Select(account => new CustomerSummary(account.Email, account.FullName, account.CreatedAt))
                .ToList();
    }

    public IReadOnlyList<AdminSummary> GetAdministrators()
    {
        lock (gate)
            return administrators.Values.OrderBy(account => account.Username)
                .Select(account => new AdminSummary(account.Username, account.FullName, account.CreatedAt))
                .ToList();
    }

    public AdminAccount? ValidateAdmin(string username, string password)
    {
        lock (gate)
        {
            if (!administrators.TryGetValue(username.Trim(), out var account))
                return null;
            return adminPasswordHasher.VerifyHashedPassword(account, account.PasswordHash, password) ==
                   PasswordVerificationResult.Failed ? null : account;
        }
    }

    public bool CreateAdmin(string username, string fullName, string password)
    {
        var administrator = new AdminAccount(username.Trim(), fullName.Trim());
        administrator.PasswordHash = adminPasswordHasher.HashPassword(administrator, password);
        lock (gate)
        {
            if (administrators.ContainsKey(administrator.Username))
                return false;
            administrators.Add(administrator.Username, administrator);
            try
            {
                var directory = Path.GetDirectoryName(administratorsFile)!;
                Directory.CreateDirectory(directory);
                var temporaryFile = administratorsFile + ".tmp";
                File.WriteAllText(temporaryFile, JsonSerializer.Serialize(administrators.Values));
                File.Move(temporaryFile, administratorsFile, true);
            }
            catch
            {
                administrators.Remove(administrator.Username);
                throw;
            }
            return true;
        }
    }

    public sealed class CustomerAccount(string email, string fullName)
    {
        public string Email { get; } = email;
        public string FullName { get; } = fullName;
        public string PasswordHash { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public sealed class AdminAccount(string username, string fullName)
    {
        public string Username { get; } = username;
        public string FullName { get; } = fullName;
        public string PasswordHash { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public sealed record CustomerSummary(string Email, string FullName, DateTime CreatedAt);
    public sealed record AdminSummary(string Username, string FullName, DateTime CreatedAt);
}
