using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class SparkleLayer : BaseComponent
    {
        private class Spark
        {
            public Image Image;
            public Vector2 From;
            public float Fall;
            public float Life;
            public float Age;
            public float Size;
        }

        [SerializeField] private Image _template;

        private readonly List<Spark> _liveList = new List<Spark>(32);

        private readonly List<Spark> _idleList = new List<Spark>(32);

        private TweenHandle _loop;

        public void Emit(Vector2 localPosition, float size, float fall, float life)
        {
            if (life <= 0f)
            {
                return;
            }
            var spark = TakeSpark();
            spark.From = localPosition;
            spark.Fall = fall;
            spark.Life = life;
            spark.Age = 0f;
            spark.Size = size;
            spark.Image.rectTransform.anchoredPosition = localPosition;
            spark.Image.rectTransform.sizeDelta = new Vector2(size, size);
            var color = spark.Image.color;
            color.a = 1f;
            spark.Image.color = color;
            spark.Image.gameObject.SetActive(true);
            _liveList.Add(spark);
            if (_loop == null)
            {
                _loop = Tween.Loop(_ => Step(Time.unscaledDeltaTime)).SetLink(this);
            }
        }

        public void Clear()
        {
            for(int i = 0; i < _liveList.Count; ++i)
            {
                Release(_liveList[i]);
            }
            _liveList.Clear();
            _loop?.Kill();
            _loop = null;
        }

        private void Step(float dt)
        {
            for(int i = _liveList.Count - 1; i >= 0; --i)
            {
                var spark = _liveList[i];
                spark.Age += dt;
                var t = spark.Age / spark.Life;
                if (t >= 1f)
                {
                    Release(spark);
                    _liveList.RemoveAt(i);
                    continue;
                }
                var rect = spark.Image.rectTransform;
                rect.anchoredPosition = spark.From + new Vector2(0f, -spark.Fall * t);
                var twinkle = Mathf.Sin(t * Mathf.PI);
                rect.localScale = Vector3.one * (0.4f + 0.6f * twinkle);
                var color = spark.Image.color;
                color.a = twinkle;
                spark.Image.color = color;
            }
            if (_liveList.Count == 0)
            {
                _loop?.Kill();
                _loop = null;
            }
        }

        private Spark TakeSpark()
        {
            if (_idleList.Count > 0)
            {
                var spark = _idleList[_idleList.Count - 1];
                _idleList.RemoveAt(_idleList.Count - 1);
                return spark;
            }
            var image = Instantiate(_template, _template.transform.parent);
            return new Spark { Image = image };
        }

        private void Release(Spark spark)
        {
            spark.Image.gameObject.SetActive(false);
            _idleList.Add(spark);
        }
    }
}
