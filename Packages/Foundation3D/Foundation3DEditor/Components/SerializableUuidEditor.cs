using System;
using RamenSea.Foundation.Extensions;
using RamenSea.Foundation3D.Components;
using UnityEditor;
using UnityEngine;

namespace RamenSea.Foundation3DEditor.Components
{
    [CustomPropertyDrawer(typeof(SerializableUuid))]
    public class SerializableUuidEditor : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            bool shouldSave = false;

            EditorGUI.BeginProperty(position, label, property);
            position = EditorGUI.PrefixLabel(position, label);
            int indentLevel = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            SerializedProperty serializedLowBytes = property.FindPropertyRelative("lowBytes");
            SerializedProperty serializedHighBytes = property.FindPropertyRelative("highBytes");

            Guid uuid = UUIDExtensions.CreateUuidFrom(serializedLowBytes.ulongValue, serializedHighBytes.ulongValue);
            string stringUuid = uuid.ToString();


            const float buttonWidth = 64f;
            var buttonRect = new Rect(position.x, position.y, buttonWidth, position.height);
            var fieldRect = new Rect(position.x + buttonWidth + 4f, position.y, position.width - buttonWidth - 4f, position.height);

            var clicksButton = Event.current.type == EventType.MouseDown && buttonRect.Contains(Event.current.mousePosition);
            if (clicksButton)
            {
                EndTextEdit();
            }
            using (new EditorGUI.DisabledScope(property.serializedObject.isEditingMultipleObjects))
            {
                if (GUI.Button(buttonRect, "Random"))
                {
                    stringUuid = Guid.NewGuid().ToString();
                    shouldSave = true;
                }
            }

            string updated = EditorGUI.DelayedTextField(fieldRect, stringUuid);
            if (shouldSave == false && stringUuid != updated)
            {
                shouldSave = true;
                stringUuid = updated;
            }

            if (shouldSave && Guid.TryParse(stringUuid, out uuid))
            {
                uuid.GetULong(out ulong lowBytes, out ulong highBytes);
                serializedLowBytes.ulongValue = lowBytes;
                serializedHighBytes.ulongValue = highBytes;
            }

            EditorGUI.indentLevel = indentLevel;
            EditorGUI.EndProperty();
        }
        private static void EndTextEdit() => GUIUtility.keyboardControl = 0;
    }
}
