#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// (2026-12-16 #SOCIAL-ROW1) How the row of social icons looks in the settings asset: one line per network, from left to
/// right in the menu, with Shown / Hidden, the page it opens and two arrows to change the order.
/// Below, the place of the row, the space between the icons and their size.
/// Same file, byte-identical, in every project that has it.
/// </summary>
[CustomPropertyDrawer(typeof(SocialIconsSettings))]
class SocialIconsDrawer : PropertyDrawer
{
    const float NameWidth = 76f, StateWidth = 70f, ArrowWidth = 22f, Gap = 4f;

    static readonly GUIContent Up = new GUIContent("\u25B2", "One place to the left in the menu.");
    static readonly GUIContent Down = new GUIContent("\u25BC", "One place to the right in the menu.");
    static readonly GUIContent StateTip = new GUIContent("", "Hidden: this icon is not in the menu and the others close the gap. The link stays here.");
    static readonly GUIContent LinkTip = new GUIContent("", "The page this icon opens (full https:// address). Empty = the icon is not shown.");

    // In the order of SocialIcon (Unity writes "You Tube", and some versions do not read InspectorName here).
    static readonly string[] Names = { "?", "Itch.io", "Instagram", "YouTube", "Facebook", "X (Twitter)", "Steam" };
    static readonly string[] Layout = { "position", "spacing", "size" };

    static float Line { get { return EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing; } }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = Line * (property.FindPropertyRelative("icons").arraySize + 1);
        foreach (string field in Layout)
            height += EditorGUI.GetPropertyHeight(property.FindPropertyRelative(field)) + EditorGUIUtility.standardVerticalSpacing;
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SerializedProperty icons = property.FindPropertyRelative("icons");
        label = EditorGUI.BeginProperty(position, label, property);
        Rect line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        EditorGUI.LabelField(line, label);

        int from = -1, to = -1;
        for (int i = 0; i < icons.arraySize; i++)
        {
            line.y += Line;
            SerializedProperty icon = icons.GetArrayElementAtIndex(i);
            SerializedProperty network = icon.FindPropertyRelative("network");
            SerializedProperty state = icon.FindPropertyRelative("state");
            SerializedProperty link = icon.FindPropertyRelative("link");

            float x = line.x + 12f;
            GUI.Label(new Rect(x, line.y, NameWidth, line.height), Names[Mathf.Clamp(network.intValue, 0, Names.Length - 1)]);
            x += NameWidth;
            Rect box = new Rect(x, line.y, StateWidth, line.height);
            EditorGUI.PropertyField(box, state, GUIContent.none);
            GUI.Label(box, StateTip);
            x += StateWidth + Gap;

            float arrows = line.xMax - 2f * ArrowWidth;
            box = new Rect(x, line.y, Mathf.Max(20f, arrows - Gap - x), line.height);
            EditorGUI.PropertyField(box, link, GUIContent.none);
            GUI.Label(box, LinkTip);
            if (string.IsNullOrWhiteSpace(link.stringValue)) GUI.Label(box, "no link: not shown", EditorStyles.centeredGreyMiniLabel);

            using (new EditorGUI.DisabledScope(i == 0))
                if (GUI.Button(new Rect(arrows, line.y, ArrowWidth, line.height), Up, EditorStyles.miniButtonLeft)) { from = i; to = i - 1; }
            using (new EditorGUI.DisabledScope(i == icons.arraySize - 1))
                if (GUI.Button(new Rect(arrows + ArrowWidth, line.y, ArrowWidth, line.height), Down, EditorStyles.miniButtonRight)) { from = i; to = i + 1; }
        }
        if (from >= 0)
        {
            icons.MoveArrayElement(from, to);
            GUI.FocusControl(null);   // the link being edited would show the text of the other one
        }

        EditorGUI.indentLevel++;
        line.y += Line;
        foreach (string field in Layout)
        {
            SerializedProperty value = property.FindPropertyRelative(field);
            line.height = EditorGUI.GetPropertyHeight(value);
            EditorGUI.PropertyField(line, value);
            line.y += line.height + EditorGUIUtility.standardVerticalSpacing;
        }
        EditorGUI.indentLevel--;
        EditorGUI.EndProperty();
    }
}
#endif
