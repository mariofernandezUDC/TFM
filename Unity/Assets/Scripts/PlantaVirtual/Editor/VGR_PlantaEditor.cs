// VGR_PlantaEditor.cs · Botones del Inspector de VGR_Planta: dejar una pieza en la entrada y retirar la de la salida.
// Solo funcionan en Play. Las teclas 7, 8, 9 y R hacen lo mismo.

using UnityEditor;
using UnityEngine;

namespace PlantaVirtual
{
    [CustomEditor(typeof(VGR_Planta))]
    public class VGR_PlantaEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var planta = (VGR_Planta)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Dejar en la entrada (solo en Play · teclas 7, 8 y 9)", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                using (new EditorGUILayout.HorizontalScope())
                    foreach (ColorPieza color in System.Enum.GetValues(typeof(ColorPieza)))
                        if (GUILayout.Button(color.ToString())) planta.DejarEnEntrada(color);
                if (GUILayout.Button("Retirar la pieza de la salida (R)")) planta.RetirarSalida();
            }
            if (Application.isPlaying) Repaint();
        }
    }
}
