using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Game.DataLoader.Sheet
{
    public class SheetLoaderWindow : EditorWindow
    {
        private string _rootUrl;
        private string _clientId;
        private string _clientSecret;
        private string _message;
        private MessageType _messageType = MessageType.Info;
        private bool _busy;

        [MenuItem("Tools/GameData/Google Sheet Settings")]
        public static void Open()
        {
            var window = GetWindow<SheetLoaderWindow>("Google Sheet Loader");
            window.minSize = new Vector2(520, 380);
            window.Show();
        }

        private void OnEnable()
        {
            _rootUrl = SheetDataSource.RootUrl;
            _clientId = SheetDataSource.ClientId;
            _clientSecret = SheetDataSource.ClientSecret;
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "본 DB 는 Drive 의 스프레드시트다. Drive 폴더 아래에 GameData(본 DB)와 Localization(번역) 폴더를 두고, 파일마다 스프레드시트 하나, 폴더 구조는 엑셀 때와 같다.\n" +
                "1) 아래에 그 Drive 루트 폴더 URL 을 넣는다.\n" +
                "2) Client Secret 을 넣고 인증한다. Secret 은 이 PC 에디터 설정에만 저장되고 저장소에는 안 올라간다.\n" +
                "3) Tools/GameData/Generate Code (Ctrl+G) 가 Drive 에서 받아 JSON, C#, 번역 번들을 만든다.",
                MessageType.Info);

            _rootUrl = Field("Drive 폴더 URL", _rootUrl, SheetDataSource.PrefRootUrl, false);
            _clientId = Field("Client ID", _clientId, SheetDataSource.PrefClientId, false);
            _clientSecret = Field("Client Secret", _clientSecret, SheetDataSource.PrefClientSecret, true);

            EditorGUILayout.Space(8);
            bool hasToken = SheetOAuthTokenStore.HasRefreshToken();
            EditorGUILayout.LabelField(hasToken ? "인증 상태: 인증됨" : "인증 상태: 인증 필요", EditorStyles.miniLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                bool ready = _busy == false && string.IsNullOrWhiteSpace(_clientId) == false && string.IsNullOrWhiteSpace(_clientSecret) == false;
                using (new EditorGUI.DisabledScope(ready == false))
                {
                    if (GUILayout.Button(hasToken ? "재인증" : "인증", GUILayout.Height(28)))
                    {
                        _ = AuthorizeAsync();
                    }
                }
                using (new EditorGUI.DisabledScope(_busy || hasToken == false))
                {
                    if (GUILayout.Button("토큰 삭제", GUILayout.Height(28), GUILayout.Width(100)))
                    {
                        SheetOAuthTokenStore.Clear();
                        Say("저장된 토큰을 삭제했다.", MessageType.Info);
                    }
                }
            }

            if (string.IsNullOrEmpty(_message) == false)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.HelpBox(_message, _messageType);
            }
        }

        private static string Field(string label, string value, string prefKey, bool masked)
        {
            EditorGUILayout.LabelField(label);
            string updated = masked ? EditorGUILayout.PasswordField(value) : EditorGUILayout.TextField(value);
            if (updated != value)
            {
                EditorPrefs.SetString(prefKey, updated ?? string.Empty);
            }
            return updated;
        }

        private async Task AuthorizeAsync()
        {
            _busy = true;
            try
            {
                Say("브라우저에서 로그인 진행 중...", MessageType.Info);
                await SheetOAuthAuthenticator.AuthorizeAsync(_clientId, _clientSecret);
                Say("인증 완료. Ctrl+G 로 Drive 에서 받아 굽는다.", MessageType.Info);
            }
            catch (Exception e)
            {
                Say($"인증 실패: {e.Message}", MessageType.Error);
                Debug.LogError($"[SheetLoader] {e}");
            }
            finally
            {
                _busy = false;
                Repaint();
            }
        }

        private void Say(string text, MessageType type)
        {
            _message = text;
            _messageType = type;
            Repaint();
        }
    }
}
