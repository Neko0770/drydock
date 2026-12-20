namespace Drydock.Core.Settings;

/// <summary>Dónde se guardan las preferencias.</summary>
public interface ISettingsStore
{
    /// <summary>Lee las preferencias. Si no hay o están rotas, devuelve las de por defecto.</summary>
    AppSettings Load();

    void Save(AppSettings settings);
}
