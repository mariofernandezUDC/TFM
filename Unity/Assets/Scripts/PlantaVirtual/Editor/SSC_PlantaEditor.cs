// SSC_PlantaEditor.cs · Botones del Inspector de SSC_Planta: mover la cámara y ver lo que ve.
// Solo funcionan en Play. Hacen lo mismo que las teclas: flechas, Inicio, Fin y C.

using UnityEditor;
using UnityEngine;

namespace PlantaVirtual
{
    [CustomEditor(typeof(SSC_Planta))]
    public class SSC_PlantaEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var planta = (SSC_Planta)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Mover la cámara (solo en Play)", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Izquierda")) planta.Ordenar("relmove_left", 10);
                    if (GUILayout.Button("Derecha")) planta.Ordenar("relmove_right", 10);
                    if (GUILayout.Button("Arriba")) planta.Ordenar("relmove_up", 10);
                    if (GUILayout.Button("Abajo")) planta.Ordenar("relmove_down", 10);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Centro")) planta.Ordenar("home");
                    if (GUILayout.Button("Almacén")) planta.Ordenar("hbw");
                    if (GUILayout.Button("Aparcar")) planta.Ordenar("park");
                }
                if (GUILayout.Button("Ver lo que ve la cámara (C)")) planta.vista.enabled = !planta.vista.enabled;
            }
            if (Application.isPlaying) Repaint();
        }
    }
}
