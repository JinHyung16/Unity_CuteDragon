using System.Collections.Generic;
using Game.Core;

namespace Game.Combat.Pooling
{
    public interface IPoolReset
    {
        void OnPoolReset();
    }

    public class ObjectPool<T> where T : class, IPoolReset, new()
    {
        private Stack<T> _stackStack;

        private int _maxIdle;

        public int Count => _stackStack.Count;

        public int Created { get; private set; }

        
        public ObjectPool(int capacity = 64)
        {
            _stackStack = new Stack<T>(capacity);
            _maxIdle = GameRoot.Instance.ConstantDataContainer.GetInt(ConstantType.ObjectPoolMaxIdle);
        }

        public T Get()
        {
            if (_stackStack.Count > 0)
            {
                return _stackStack.Pop();
            }
            Created++;
            return new T();
        }

        public void Release(T item)
        {
            if (item == null || _stackStack.Count >= _maxIdle)
            {
                return;
            }
            item.OnPoolReset();
            _stackStack.Push(item);
        }

        public void ReleaseAll(List<T> items)
        {
            if (items == null)
            {
                return;
            }

            foreach (var item in items)
            {
                Release(item);
            }

            items.Clear();
        }

        public void Prewarm(int count)
        {
            for(int i = 0; i < count && _stackStack.Count < _maxIdle; ++i)
            {
                Created++;
                var item = new T();
                item.OnPoolReset();
                _stackStack.Push(item);
            }
        }
    }
}
