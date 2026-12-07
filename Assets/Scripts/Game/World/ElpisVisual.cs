using Game.Core;
using Game.DataLoader;
using UnityEngine;

namespace Game.World
{
    public class ElpisVisual : MonoBehaviour
    {
        [SerializeField] private Transform _bank;

        [SerializeField] private Transform _bankRoll;

        private const float CharacterFacesUpDegrees = -90f;

        private CharacterVisual _character;

        private string _characterPath;

        private int _sortingBase;

        private float _displaySize = 6f;

        private float _alpha = 1f;

        private Color _bodyTint = Color.white;

        private CharacterVisual _tinted;

        private Transform[] _poseArray;

        private Transform[] _poseSourceArray;

        private CharacterVisual _poseCharacter;

        private CharacterVisual _poseSourceCharacter;

        private void Awake()
        {
            var copied = _bankRoll.GetComponentsInChildren<CharacterVisual>(true);
            for(int i = 0; i < copied.Length; ++i)
            {
                if (copied[i] != _character)
                {
                    Destroy(copied[i].gameObject);
                }
            }
        }

        public void SetCharacter(string characterPath)
        {
            BindCharacter(characterPath);
        }

        public void SetSortingBase(int order)
        {
            _sortingBase = order;
            if (_character != null)
            {
                _character.SetSortingBase(order);
            }
        }

        public void SetDisplaySize(float size)
        {
            if (size <= 0f)
            {
                return;
            }
            _displaySize = size;
            ApplyCharacterSize();
        }

        public void SetBank(float bank)
        {
            var combatElpisStyleData = GameRoot.Instance.CombatElpisStyleDataContainer.Data;
            if (Mathf.Abs(bank) < combatElpisStyleData.BankThreshold)
            {
                _bank.localRotation = Quaternion.identity;
                _bank.localScale = Vector3.one;
                _bankRoll.localRotation = Quaternion.identity;
                return;
            }

            BankRoll.Ship(bank, combatElpisStyleData.BankSqueeze, combatElpisStyleData.BankShear,
                out var outerDegrees, out var scaleX, out var scaleY, out var innerDegrees);
            _bank.localRotation = Quaternion.Euler(0f, 0f, outerDegrees);
            _bank.localScale = new Vector3(scaleX, scaleY, 1f);
            _bankRoll.localRotation = Quaternion.Euler(0f, 0f, innerDegrees);
        }

        public void SetAlpha(float alpha)
        {
            if (_character == null || (_tinted == _character && Mathf.Approximately(_alpha, alpha)))
            {
                return;
            }
            _alpha = alpha;
            _tinted = _character;
            _character.SetTint(new Color(_bodyTint.r, _bodyTint.g, _bodyTint.b, alpha));
        }

        public void SetBodyTint(Color color)
        {
            _bodyTint = color;
            _tinted = null;
            SetAlpha(_alpha);
        }

        public void SetFlash(float amount, Color color)
        {
            if (_character != null)
            {
                _character.SetFlash(amount, color);
            }
        }

        public void SetSilhouette(Material material, Color fill)
        {
            if (_character != null)
            {
                _character.SetSilhouette(material, fill);
            }
        }

        public void CopyPose(ElpisVisual source)
        {
            if (_character == null || source._character == null)
            {
                return;
            }
            if (_poseCharacter != _character || _poseSourceCharacter != source._character)
            {
                _poseCharacter = _character;
                _poseSourceCharacter = source._character;
                _poseArray = _character.GetComponentsInChildren<Transform>(true);
                _poseSourceArray = source._character.GetComponentsInChildren<Transform>(true);
            }
            var count = Mathf.Min(_poseArray.Length, _poseSourceArray.Length);
            for(int i = 0; i < count; ++i)
            {
                var from = _poseSourceArray[i];
                var to = _poseArray[i];
                to.localPosition = from.localPosition;
                to.localRotation = from.localRotation;
                to.localScale = from.localScale;
            }
        }

        public void Animate(float time)
        {
            if (_character == null)
            {
                return;
            }
            _character.Animate(time);
        }

        private void BindCharacter(string characterPath)
        {
            if (_character != null && _characterPath == characterPath)
            {
                ApplyCharacterSize();
                return;
            }
            ReleaseCharacter();
            if (string.IsNullOrEmpty(characterPath))
            {
                return;
            }

            var prefab = CharacterLoader.Instance.Get(characterPath);
            if (prefab == null)
            {
                return;
            }
            _character = Instantiate(prefab, _bankRoll, false);
            _characterPath = characterPath;
            _character.transform.localRotation = Quaternion.Euler(0f, 0f, CharacterFacesUpDegrees);
            _character.SetSortingBase(_sortingBase);
            ApplyCharacterSize();
        }

        private void ReleaseCharacter()
        {
            if (_character == null)
            {
                return;
            }
            _character.gameObject.SetActive(false);
            Destroy(_character.gameObject);
            _character = null;
            _characterPath = null;
        }

        private void ApplyCharacterSize()
        {
            if (_character == null)
            {
                return;
            }
            var padding = GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.ElpisHullFitPadding);
            var size = _displaySize * padding;
            _character.FitHeight(size);
        }
    }
}
