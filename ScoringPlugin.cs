using System;
using System.Collections.Generic;
using System.Globalization;

namespace SNNF.BQ.Plugins.Scoring;

/// <summary>
/// Contract every scoring plugin must implement.
/// </summary>
public interface IScoringPlugin
{
    string PluginName { get; }
    string ClassName { get; }

    ScoringPluginResult Execute(IPluginContext context, ISystemParameters system);
}

/// <summary>
/// Thin wrapper around the raw key/value bag the host passes in.
/// </summary>
public interface IPluginContext
{
    string GetString(string key);
    int GetInt(string key);
    decimal GetDecimal(string key);
}

/// <summary>
/// Access to global system / section parameters.
/// </summary>
public interface ISystemParameters
{
    IParamValues GetParamValues();
}

public interface IParamValues
{
    string GetString(string section, string name, string defaultValue);
}

/// <summary>
/// Dictionary-backed context – useful for unit tests.
/// </summary>
public class DictionaryPluginContext : IPluginContext
{
    private readonly Dictionary<string, string> _data;

    public DictionaryPluginContext(Dictionary<string, string> data)
    {
        _data = data ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    public string GetString(string key) => _data.TryGetValue(key, out var v) ? v : null;

    public int GetInt(string key)
    {
        _ = int.TryParse(GetString(key), out var r);
        return r;
    }

    public decimal GetDecimal(string key)
    {
        _ = decimal.TryParse(
            GetString(key),
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out var r);

        return r;
    }
}
