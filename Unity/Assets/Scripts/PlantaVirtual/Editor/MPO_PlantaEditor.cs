// MPO_PlantaEditor.cs · Botones del Inspector de MPO_Planta para colocar y quitar piezas (M3).
// Solo funcionan en Play. Las teclas 4, 5, 6 y 0 hacen lo mismo.

using UnityEditor;
using UnityEngine;

namespace PlantaVirtual
{
    [CustomEditor(typeof(MPO_Planta))]
    public class MPO_PlantaEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var planta = (MPO_Planta)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Piezas en el horno (solo en Play · teclas 4, 5, 6 y 0)", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Pieza blanca")) planta.ColocarPieza(ColorPieza.Blanca);
                    if (GUILayout.Button("Pieza roja")) planta.ColocarPieza(ColorPieza.Roja);
                    if (GUILayout.Button("Pieza azul")) planta.ColocarPieza(ColorPieza.Azul);
                }
                if (GUILayout.Button("Quitar todas")) planta.QuitarTodas();
            }
            if (Application.isPlaying) Repaint();
        }
    }
}
