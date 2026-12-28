// HBW_PlantaEditor.cs · Botones del Inspector de HBW_Planta para pedir que se guarde o se saque una pieza.
// Solo funcionan en Play y con el programa en marcha. Las teclas 7, 8 y 9 (con Mayús, sacar) hacen lo mismo.

using UnityEditor;
using UnityEngine;

namespace PlantaVirtual
{
    [CustomEditor(typeof(HBW_Planta))]
    public class HBW_PlantaEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var planta = (HBW_Planta)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Pedidos (solo en Play · teclas 7, 8 y 9; con Mayús, sacar)", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
                foreach (bool guardar in new[] { true, false })
                    using (new EditorGUILayout.HorizontalScope())
                        foreach (ColorPieza color in System.Enum.GetValues(typeof(ColorPieza)))
                            if (GUILayout.Button($"{(guardar ? "Guardar" : "Sacar")} {color.ToString().ToLower()}")) planta.Pedir(guardar, color);
            if (Application.isPlaying) Repaint();
        }
    }
}
