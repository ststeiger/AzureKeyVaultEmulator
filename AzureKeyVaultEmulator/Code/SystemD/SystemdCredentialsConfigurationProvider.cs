
namespace AzureKeyVaultEmulator;


using Microsoft.Extensions.Configuration; // for AsEnumerable, Add* 


public class SystemdCredentialsConfigurationProvider 
    : Microsoft.Extensions.Configuration.ConfigurationProvider
{
    private readonly SystemdCredentialsConfigurationSource _source;

    public SystemdCredentialsConfigurationProvider(
        SystemdCredentialsConfigurationSource source
    )
    {
        _source = source;
    }

    public override void Load()
    {
        string? credDir = _source.CredentialsDirectory
            ?? System.Environment.GetEnvironmentVariable("CREDENTIALS_DIRECTORY");

        if (credDir is null || !System.IO.Directory.Exists(credDir))
            return;

        System.Func<string, string> mapper = _source.KeyMapper ?? DefaultKeyMapper;

        foreach (string file in System.IO.Directory.EnumerateFiles(credDir))
        {
            string credentialName = System.IO.Path.GetFileName(file);

            // Detect JSON / YAML and load hierarchically
            if (IsJson(file))
            {
                LoadJsonCredential(file);
                continue;
            }

            if (IsYaml(file))
            {
                LoadYamlCredential(file);
                continue;
            }

            // Plain value — map to a single key
            string configKey = mapper(credentialName);
            Data[configKey] = System.IO.File.ReadAllText(file).Trim();
        }
    }

    private void LoadJsonCredential(string file)
    {
        Microsoft.Extensions.Configuration.IConfigurationRoot configuration = 
            new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddJsonFile(file, optional: false, reloadOnChange: false)
            .Build();

        foreach (System.Collections.Generic.KeyValuePair<string, string?> kv in configuration.AsEnumerable())
        {
            Data[kv.Key] = kv.Value;
        }
    }

    private void LoadJsonCredential(System.IO.Stream stream)
    {
        Microsoft.Extensions.Configuration.IConfigurationRoot configuration = 
            new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddJsonStream(stream)
            .Build();

        foreach (System.Collections.Generic.KeyValuePair<string, string?> kv in configuration.AsEnumerable())
        {
            //if (kv.Value is not null)
            Data[kv.Key] = kv.Value;
        }
    }

    private void LoadYamlCredential(System.IO.Stream stream)
    {
        if (stream.CanSeek)
            stream.Position = 0;

        Microsoft.Extensions.Configuration.IConfigurationRoot configuration = 
            new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddYamlStream(stream)
            .Build();

        foreach (System.Collections.Generic.KeyValuePair<string, string?> kv in configuration.AsEnumerable())
        {
            // if (kv.Value is not null)
            Data[kv.Key] = kv.Value;
        }
    }

    private void LoadYamlCredential(string file)
    {
        using System.IO.FileStream stream = System.IO.File.OpenRead(file);

        LoadYamlCredential(stream);
    }


    private static bool IsJson(string file)
    {
        if (System.IO.Path.GetExtension(file).Equals(".json", System.StringComparison.OrdinalIgnoreCase))
            return true;

        // No extension — sniff the first non-whitespace character
        return SniffFirstChar(file) == '{';
    }

    private static bool IsYaml(string file)
    {
        string ext = System.IO.Path.GetExtension(file);
        return ext.Equals(".yaml", System.StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".yml", System.StringComparison.OrdinalIgnoreCase);
    }

    private static char SniffFirstChar(string file)
    {
        using System.IO.StreamReader reader = new System.IO.StreamReader(file);
        while (!reader.EndOfStream)
        {
            char ch = (char)reader.Read();
            if (!char.IsWhiteSpace(ch)) return ch;
        }
        return '\0';
    }

    private static string DefaultKeyMapper(string credentialName)
    {
        string machine = System.Environment.MachineName;
        if (credentialName.EndsWith("_connection", System.StringComparison.OrdinalIgnoreCase))
        {
            string dbName = credentialName[..^"_connection".Length];
            return $"ConnectionStrings:{dbName}:{machine}";
        }
        return $"{credentialName}:{machine}";
    }
}