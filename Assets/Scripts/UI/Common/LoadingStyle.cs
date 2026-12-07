using UnityEngine;

namespace Game.UI
{
    [CreateAssetMenu(fileName = "LoadingStyle", menuName = "Custom/UI/Loading Style")]
    public class LoadingStyle : ScriptableObject
    {
        [Header("진행 — 최소 시간과 대기 지점")]
        [SerializeField] private float _minSeconds = 3f;
        [SerializeField] private float _waitProgress = 0.92f;
        [SerializeField] private float _followRate = 6f;
        [SerializeField] private float _snapProgress = 0.985f;
        [SerializeField] private float _deltaTimeMax = 0.1f;

        [Header("걷힘 — 완료 뒤 유지·페이드·숨김")]
        [SerializeField] private float _fadeInSeconds = 0.38f;
        [SerializeField] private float _holdSeconds = 0.42f;
        [SerializeField] private float _fadeOutSeconds = 0.38f;
        [SerializeField] private float _hideSeconds = 0.4f;

        [Header("빌드 표기")]
        [SerializeField] private string _versionPrefix = "build ";

        public float MinSeconds => _minSeconds;
        public float WaitProgress => _waitProgress;
        public float FollowRate => _followRate;
        public float SnapProgress => _snapProgress;
        public float DeltaTimeMax => _deltaTimeMax;
        public float FadeInSeconds => _fadeInSeconds;
        public float HoldSeconds => _holdSeconds;
        public float FadeOutSeconds => _fadeOutSeconds;
        public float HideSeconds => _hideSeconds;
        public string VersionPrefix => _versionPrefix;
    }
}
