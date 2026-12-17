using Microsoft.JSInterop;
using System.Text.Json;

namespace PasswordGenerator;

public sealed class ProfileStore(IJSRuntime js)
{
    private const string Key = "PasswordGenerator.profiles.v1";
    private string? snapshot;
    public List<PasswordProfile> Profiles { get; private set; } = [];
    public bool Loaded { get; private set; }

    public async Task Load()
    {
        Loaded = false;
        snapshot = await js.InvokeAsync<string?>("localStorage.getItem", Key);
        Profiles = snapshot is null ? [PasswordProfile.Default] :
            JsonSerializer.Deserialize(snapshot, ProfileJson.Default.ListPasswordProfile) ?? throw new JsonException();
        if (Profiles.Any(p => p is null || p.Validate() != null)) throw new JsonException();
        Loaded = true;
    }

    public string Unique(string name)
    {
        var candidate = name;
        for (int n = 2; Profiles.Any(p => p.Name == candidate); n++)
            candidate = $"{name} ({n})";
        return candidate;
    }

    public async Task Save(int index, PasswordProfile? profile)
    {
        if (!Loaded || snapshot != await js.InvokeAsync<string?>("localStorage.getItem", Key))
            throw new InvalidOperationException("保存内容が変更されました。一覧に戻って読み直してください。");
        var next = Profiles.ToList();
        if (profile is null) next.RemoveAt(index);
        else
        {
            if (profile.Validate() is string error) throw new FormatException(error);
            if (Profiles.Where((_, i) => i != index).Any(p => p.Name == profile.Name))
                throw new FormatException("同じ設定名が使われています。別の名前を入力してください。");
            if (index < 0) next.Add(profile);
            else next[index] = profile;
        }
        var json = JsonSerializer.Serialize(next, ProfileJson.Default.ListPasswordProfile);
        if (snapshot != json) await js.InvokeVoidAsync("localStorage.setItem", Key, json);
        snapshot = json;
        Profiles = next;
    }

    public ValueTask Export(PasswordProfile profile) =>
        js.InvokeVoidAsync("downloadProfile", profile.Name,
            JsonSerializer.Serialize(profile, ProfileJson.Default.PasswordProfile));
}
