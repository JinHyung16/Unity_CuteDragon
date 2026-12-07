using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Utility
{
    public class UIConfigColorList
        : UIChangeComponent<Graphic, ColorType>
    {
        protected override void Set(Graphic target, ColorType value)
        {
            var color = ColorHelper.Get(value);
            target.color = new Color(color.r, color.g, color.b, target.color.a);
        }

#if UNITY_EDITOR

        [CustomEditor(typeof(UIConfigColorList), true)]
        class UIConfigColorListEditor : UIChangeComponentEditor
        {
            protected override string GetName()
            {
                return "ConfigColor";
            }

            protected override void OnAddChangedValue(SerializedProperty property)
            {
                property.enumValueIndex = 0;
            }
        }
#endif
    }
}
