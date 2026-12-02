namespace DcsChatAssistant.Services;
internal static class UiText
{
    public const bool English = true;
    private static readonly Dictionary<string,string> Map=new()
    {
        ["追加"]="Add",["編集"]="Edit",["翻訳指示"]="Translation Instructions",["更新"]="Update",["ロール名"]="Role name",["役割・翻訳指示"]="Role / Instructions",["文体"]="Style",["専門用語・固有名詞の翻訳方針"]="Terminology",["ロール設定"]="Role settings",["登録済みロール"]="Saved roles",["新規"]="New",["削除"]="Delete",["キャンセル"]="Cancel",["変更を保存"]="Save changes",["翻訳ロール管理"]="Translation roles",["プレイヤー名に含む文字列"]="Player name contains",["表示する"]="Display",["翻訳する"]="Translate",["登録"]="Register",["閉じる"]="Close",["表示"]="Display",["翻訳"]="Translate",["翻訳対象・表示項目設定"]="Chat Filter",["入力欄でショートカットキーを押してください。"]="Press the shortcut in the input field.",["初期値"]="Reset",["保存"]="Save",["ショートカットキー設定"]="Hotkey settings",["OpenAI APIキー"]="OpenAI API key",["使用モデル名"]="Model",["APIキーはWindows DPAPIで暗号化し、このWindowsユーザーの環境に保存します。"]="The API key is encrypted with Windows DPAPI and stored for this Windows user.",["APIキーを表示"]="Show API key",["APIキー削除"]="Delete API key",["接続テスト"]="Test connection",["推論レベル"]="Reasoning effort",["OpenAI APIキー管理"]="OpenAI API settings",["※システムは削除・名称変更不可。大文字・小文字は区別しません。\n※設定変更後に受信したチャットから適用します。"]="System cannot be renamed or deleted. Matching is case-insensitive. Changes apply to new messages."
    };
    public static string T(string s)=>Map.TryGetValue(s,out var t)?t:s;
    private static string Localize(string s) => T(s);
    public static void Apply(Control c)
    {
        if(c is Label or Button or CheckBox or Form or GroupBox) c.Text=Localize(c.Text);
        if(c is ListView list) foreach(ColumnHeader col in list.Columns) col.Text=Localize(col.Text);
        foreach(Control child in c.Controls) Apply(child);
    }
}
