using UnityEditor;
using UnityEngine;

namespace TrainOut.EditorTools
{
    public sealed class LevelPicker : EditorWindow
    {
        int number=1;
        bool focusNumber;
        const string InputName="LevelNumber";

        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.ExitingPlayMode) TrainGame.EditorTestLevel=0;
            };
        }

        [MenuItem("Train Out/Go to Level...",false,1)]
        static void Open()
        {
            var window=GetWindowWithRect<LevelPicker>(new Rect(0,0,400,360),false,"Go to Level");
            window.minSize=new Vector2(380,352);
            var game=FindAnyObjectByType<TrainGame>();
            window.number=game ? game.EditorLevel : 1;
            window.focusNumber=true;
            window.Focus();
        }

        void OnInspectorUpdate()=>Repaint();

        void Go(TrainGame game,int target)
        {
            GUI.FocusControl(null);
            number=target;
            game.TestLevel(target);
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        void OnGUI()
        {
            var game=FindAnyObjectByType<TrainGame>();
            if(!game || !game.isActiveAndEnabled || game.Board==null)
            {
                EditorGUILayout.HelpBox("Open the TrainOut scene to select a level.",MessageType.Info);
                return;
            }
            EditorGUILayout.Space(8);
            var e=Event.current;
            bool enter=e.type==EventType.KeyDown && (e.keyCode==KeyCode.Return || e.keyCode==KeyCode.KeypadEnter);
            bool pending=!EditorApplication.isPlaying && TrainGame.EditorTestLevel>0;
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"Level (1–{Layouts.Count})",GUILayout.Width(98));
            GUI.SetNextControlName(InputName);
            number=EditorGUILayout.IntField(number);
            if(focusNumber)
            {
                EditorGUI.FocusTextInControl(InputName);
                focusNumber=false;
            }
            bool valid=number>=1 && number<=Layouts.Count;
            using(new EditorGUI.DisabledScope(!valid))
            {
                if(GUILayout.Button("Go",GUILayout.Width(75)) || (valid && enter))
                {
                    if(enter && e.type!=EventType.Used) e.Use();
                    Go(game,number);
                }
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(6);
            for(int first=1;first<=Layouts.Count;first+=10)
            {
                EditorGUILayout.BeginHorizontal();
                for(int n=first;n<first+10 && n<=Layouts.Count;n++)
                {
                    var color=GUI.backgroundColor;
                    if(game.EditorLevel==n) GUI.backgroundColor=new Color(.25f,.75f,1f);
                    if(GUILayout.Button(n.ToString(),GUILayout.Width((position.width-44)/10),GUILayout.Height(23)))
                        Go(game,n);
                    GUI.backgroundColor=color;
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.Space(6);
            if(pending)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label($"Next Play starts at Level {TrainGame.EditorTestLevel}.");
                if(GUILayout.Button("Clear",GUILayout.Width(75)))
                {
                    TrainGame.EditorTestLevel=0;
                    game.Load(game.initialLevel);
                    number=game.EditorLevel;
                    EditorApplication.QueuePlayerLoopUpdate();
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.LabelField("Testing a level won't change saved progress.",EditorStyles.miniLabel);
        }
    }
}
