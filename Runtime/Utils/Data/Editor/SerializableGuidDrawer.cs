using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LuckiusDev.Utils
{
    [CustomPropertyDrawer(typeof(SerializableGuid))]
    public class SerializableGuidDrawer : PropertyDrawer
    {
        private const float k_buttonWidth = 24f;
        private const float k_spacing = 2f;

        private static readonly string[] s_guidParts = { "part1", "part2", "part3", "part4" };

        private const string k_isResetName = "m_isReset";

        private static GUIContent s_copyContent;
        private static GUIContent s_resetContent;
        private static GUIContent s_regenerateContent;
        private static GUIStyle s_buttonStyle;

        private static SerializedProperty[] GetGuidParts(SerializedProperty property)
        {
            var values = new SerializedProperty[s_guidParts.Length];
            for (int i = 0; i < s_guidParts.Length; i++)
            {
                values[i] = property.FindPropertyRelative(s_guidParts[i]);
            }

            return values;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            InitializeStyles();
            InitializeGuid(property);

            label = EditorGUI.BeginProperty(position, label, property);

            // Handled before drawing the controls so the text field cannot consume the click.
            bool hasRightClicked = Event.current.type == EventType.MouseUp && Event.current.button == 1;
            if (hasRightClicked && position.Contains(Event.current.mousePosition))
            {
                ShowContextMenu(property.Copy());
                Event.current.Use();
            }

            Rect contentRect = EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), label);

            // PrefixLabel already applies the indentation, so the controls must not add it again.
            int indentLevel = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            SerializedProperty[] guidParts = GetGuidParts(property);
            bool isInitialized = guidParts.All(x => x != null);

            float buttonsWidth = 3 * (k_buttonWidth + k_spacing);
            Rect fieldRect = new Rect(contentRect.x, contentRect.y, contentRect.width - buttonsWidth, contentRect.height);
            Rect buttonRect = new Rect(fieldRect.xMax + k_spacing, contentRect.y, k_buttonWidth, contentRect.height);

            // A selectable label with the text field style is readonly but still allows selecting the text.
            string text = isInitialized ? BuildGuidString(guidParts) : "GUID Not Initialized";
            EditorGUI.SelectableLabel(fieldRect, text, EditorStyles.textField);

            using (new EditorGUI.DisabledScope(!isInitialized))
            {
                if (GUI.Button(buttonRect, s_copyContent, s_buttonStyle))
                {
                    CopyGuid(property);
                }

                buttonRect.x += k_buttonWidth + k_spacing;
                if (GUI.Button(buttonRect, s_resetContent, s_buttonStyle))
                {
                    ResetGuid(property);
                    // The confirmation dialog interrupts the GUI pass, so stop it here.
                    GUIUtility.ExitGUI();
                }

                buttonRect.x += k_buttonWidth + k_spacing;
                if (GUI.Button(buttonRect, s_regenerateContent, s_buttonStyle))
                {
                    RegenerateGuid(property);
                    GUIUtility.ExitGUI();
                }
            }

            EditorGUI.indentLevel = indentLevel;
            EditorGUI.EndProperty();
        }

        // Gives a GUID to a field that is empty and has never been reset by the user.
        private static void InitializeGuid(SerializedProperty property)
        {
            // With several objects selected, they would all receive the same GUID.
            if (EditorApplication.isPlaying || property.serializedObject.isEditingMultipleObjects) return;

            SerializedProperty[] guidParts = GetGuidParts(property);
            SerializedProperty isReset = property.FindPropertyRelative(k_isResetName);
            if (isReset == null || guidParts.Any(x => x == null)) return;
            if (isReset.boolValue || guidParts.Any(x => x.uintValue != 0)) return;

            SetNewGuid(guidParts);
            // Without undo, so that undoing cannot bring back the empty value.
            property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetNewGuid(SerializedProperty[] guidParts)
        {
            byte[] bytes = Guid.NewGuid().ToByteArray();
            for (int i = 0; i < guidParts.Length; i++)
            {
                guidParts[i].uintValue = BitConverter.ToUInt32(bytes, i * 4);
            }
        }

        private static void InitializeStyles()
        {
            if (s_buttonStyle != null) return;

            s_copyContent = CreateIconContent("TreeEditor.Duplicate", "Copy GUID");
            s_resetContent = CreateIconContent("TreeEditor.Trash", "Reset GUID");
            s_regenerateContent = CreateIconContent("Refresh", "Regenerate GUID");
            s_buttonStyle = new GUIStyle(EditorStyles.miniButton) { padding = new RectOffset(2, 2, 2, 2) };
        }

        // Copies the icon into a new GUIContent to avoid changing the tooltip of Unity's cached one.
        private static GUIContent CreateIconContent(string iconName, string tooltip)
        {
            return new GUIContent(EditorGUIUtility.IconContent(iconName).image, tooltip);
        }

        private void ShowContextMenu(SerializedProperty property)
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Copy GUID"), false, () => CopyGuid(property));
            menu.AddItem(new GUIContent("Reset GUID"), false, () => ResetGuid(property));
            menu.AddItem(new GUIContent("Regenerate GUID"), false, () => RegenerateGuid(property));
            menu.ShowAsContext();
        }

        private void CopyGuid(SerializedProperty property)
        {
            if (GetGuidParts(property).Any(x => x == null)) return;

            string guid = BuildGuidString(GetGuidParts(property));
            EditorGUIUtility.systemCopyBuffer = guid;
            Debug.Log($"GUID copied to clipboard: {guid}");
        }

        private void ResetGuid(SerializedProperty property)
        {
            const string k_warning = "Are you sure you want to reset the GUID?";
            if (!EditorUtility.DisplayDialog("Reset GUID", k_warning, "Yes", "No")) return;

            foreach (var part in GetGuidParts(property))
            {
                part.uintValue = 0;
            }

            property.FindPropertyRelative(k_isResetName).boolValue = true;

            property.serializedObject.ApplyModifiedProperties();
            Debug.Log("GUID has been reset.");
        }

        private void RegenerateGuid(SerializedProperty property)
        {
            const string k_warning = "Are you sure you want to regenerate the GUID?";
            if (!EditorUtility.DisplayDialog("Regenerate GUID", k_warning, "Yes", "No")) return;

            SetNewGuid(GetGuidParts(property));
            property.FindPropertyRelative(k_isResetName).boolValue = false;
            property.serializedObject.ApplyModifiedProperties();
            Debug.Log("GUID has been regenerated.");
        }

        private static string BuildGuidString(SerializedProperty[] guidParts)
        {
            return new StringBuilder()
                .AppendFormat("{0:X8}", guidParts[0].uintValue)
                .AppendFormat("{0:X8}", guidParts[1].uintValue)
                .AppendFormat("{0:X8}", guidParts[2].uintValue)
                .AppendFormat("{0:X8}", guidParts[3].uintValue)
                .ToString();
        }
    }
}