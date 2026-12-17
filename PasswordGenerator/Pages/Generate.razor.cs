using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace PasswordGenerator.Pages;

public partial class Generate
{
    [Parameter] public int Index { get; set; }
    private int selected;
    private string name = "";
    private List<CharacterRule> rules = [];
    private string? message, copyError;
    private sealed class Result(string password)
    {
        public string Password { get; } = password;
    }
    private readonly List<Result> results = [];
    private Result? copied;
    private PasswordProfile Draft => new(name.Trim(), rules);
    private bool Dirty => selected < 0 || name != Store.Profiles[selected].Name ||
        !rules.SequenceEqual(Store.Profiles[selected].Rules);

    protected override void OnParametersSet()
    {
        selected = -1;
        if (!Store.Loaded || Index < -1 || Index >= Store.Profiles.Count)
        {
            Nav.NavigateTo(string.Empty, replace: true);
            return;
        }
        selected = Index;
        var profile = selected < 0 ? PasswordProfile.Default : Store.Profiles[selected];
        name = selected < 0 ? Store.Unique("新しい設定") : profile.Name;
        rules = [.. profile.Rules];
        Clear();
    }

    private void SetCount(int index, ChangeEventArgs args) =>
        rules[index] = rules[index] with { Count = int.TryParse(args.Value?.ToString(), out int n) ? n : -1 };

    private void AddRule()
    {
        int index = rules.FindIndex(r => r.Characters is null);
        rules.Insert(index < 0 ? rules.Count : index, new(1, ""));
    }

    private void Duplicate()
    {
        name = Store.Unique(name.Trim() + " のコピー");
        selected = -1;
        message = "生成すると新しい設定として保存されます。";
    }

    private async Task Back()
    {
        if (!Dirty || await JS.InvokeAsync<bool>("confirm", "未保存の変更を破棄して一覧に戻りますか？"))
            Nav.NavigateTo(string.Empty);
    }

    private async Task Delete()
    {
        if (!await JS.InvokeAsync<bool>("confirm", $"「{Store.Profiles[selected].Name}」を削除しますか？")) return;
        try
        {
            await Store.Save(selected, null);
            selected = -1;
            Nav.NavigateTo(string.Empty, replace: true);
        }
        catch (InvalidOperationException ex) { message = ex.Message; }
        catch (JSException) { message = "削除できませんでした。"; }
    }

    private async Task Export()
    {
        try { await Store.Export(Draft); }
        catch (JSException) { message = "設定を出力できませんでした。"; }
    }

    private async Task SaveAndGenerate()
    {
        var profile = new PasswordProfile(name.Trim(), [.. rules]);
        try
        {
            await Store.Save(selected, profile);
            if (selected < 0) selected = Store.Profiles.Count - 1;
            name = profile.Name;
            results.Insert(0, new(profile.Generate()));
            message = null;
            copied = null;
        }
        catch (FormatException ex) { message = ex.Message; }
        catch (InvalidOperationException ex) { message = ex.Message; }
        catch (JSException) { message = "設定を保存できません。ブラウザのストレージを確認してください。"; }
    }

    private void Clear()
    {
        results.Clear();
        copied = null;
        copyError = null;
    }

    private async Task Copy(Result result)
    {
        try
        {
            await JS.InvokeVoidAsync("navigator.clipboard.writeText", result.Password);
            copied = result;
            copyError = null;
        }
        catch (JSException) { copyError = "コピーできません。文字列を選択してコピーしてください。"; }
    }
}
