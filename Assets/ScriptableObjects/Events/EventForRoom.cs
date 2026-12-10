using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;
using UnityEditor;
public enum EventModTypes
{
    Leave,
    STATS, // modifierType enum insantiated in Attatchments scriptiable object.
    ITEMS,
    OPTION,
    EVENTTEXT,
    EVENT,
    SCENES,
    ENEMYMOD,
    TIME
    // SPECIAL SCENES
    // MOVE LOCATION
}
[Serializable]
public class EventModifier
{
    public EventModTypes type;
    #region STATS
    public bool score;
    public ModifierType modifierType;
    public float value;
    #endregion
    #region ITEMS
    public bool isGiving = true;
    public AttachmentType itemType;
    public Rarity rarity;
    public Attachment item;
    public bool RandomEquiped;
    #endregion
    #region OPTION
    public int optionIndex;
    public string optionText;
    [SerializeReference] public EventMods modifiers;
    public bool markedOut;// ToDo make this shit work.
    #endregion
    #region EVENTTEXT
    public string newEventText;
    #endregion
    #region EVENT
    public EventForRoom newEvent;
    #endregion
    #region SCENES
    public RoomType newScene;
    #endregion
    #region ENEMYMOD
    public bool isAdding;
    public bool isPerm;
    public bool canBeFound;
    public MonoBehaviour mod;
    public int howManyFlors;
    #endregion
    #region TIME
    public float timeChange; //TODO make this value and posNeg
    public bool timeChangeIsPos;
    #endregion
}
[Serializable]
public class EventMods
{
    public List<EventModifier> eventModifier = new List<EventModifier>();
}

[CreateAssetMenu(fileName = "EventForRoom", menuName = "Scriptable Objects/EventForRoom")]
public class EventForRoom : ScriptableObject
{
    public Sprite backgroundImage;
    public string eventText;
    public List<string> options = new List<string>();
    public List<EventMods> eventMods = new List<EventMods>();
}

#if UNITY_EDITOR
[CustomEditor(typeof(EventForRoom))]
public class EventForRoomEditor : Editor
{
    public override void OnInspectorGUI()
    {
        GUIStyle centeredHeader = new GUIStyle(EditorStyles.boldLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = 13
        };
        GUIStyle centeredSubHeader = new GUIStyle(EditorStyles.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = 11
        };

        var script = (EventForRoom)target;

        Undo.RecordObject(script, "Modify EventForRoom");
        script.backgroundImage = (Sprite)EditorGUILayout.ObjectField("Background Image", script.backgroundImage, typeof(Sprite), false);
        script.eventText = EditorGUILayout.TextField("Event Text", script.eventText);
        EditorGUILayout.Space(10);
        EditorGUILayout.HelpBox("Options Must be between 2 and 4 or it will break the UI", MessageType.Warning);
        if (GUILayout.Button("add new option"))
        {
            script.options.Add("New Option");
            script.eventMods.Add(new EventMods());
        }
        for (int i = 0; i < script.options.Count; i++)
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"Option {i + 1}",centeredHeader);
            EditorGUILayout.Space(5);
            script.options[i] = EditorGUILayout.TextField("Option Text", script.options[i]);
            if (GUILayout.Button("Add modifier"))
            {
                script.eventMods[i].eventModifier.Add(new EventModifier());
            }
            for (int j = 0; j < script.eventMods[i].eventModifier.Count; j++)
            {
                EditorGUILayout.Space(5);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"Modifier {j + 1}",centeredSubHeader);
                EditorGUILayout.Space(5);
                var modifier = script.eventMods[i].eventModifier[j];
                modifier.type = (EventModTypes)EditorGUILayout.EnumPopup("Type", modifier.type);
                switch (modifier.type)
                {
                    case EventModTypes.Leave:
                        EditorGUILayout.HelpBox("This modifier will cause the event to end and leave the room.",MessageType.Info);
                        EditorGUILayout.HelpBox("waring this should probably be the last modifier in the list, as it will end the event and not run any other modifiers after it propably.", MessageType.Warning);
                        break;
                    case EventModTypes.STATS:
                        modifier.score = EditorGUILayout.Toggle("Changes Score?", modifier.score);
                        if (!modifier.score)
                        {
                            modifier.modifierType = (ModifierType)EditorGUILayout.EnumPopup("Modifier Type", modifier.modifierType);
                        }
                        modifier.value = EditorGUILayout.FloatField("Value", modifier.value);
                        break;
                    case EventModTypes.ITEMS:
                        modifier.isGiving = EditorGUILayout.Toggle("Is give?", modifier.isGiving);
                        if (modifier.isGiving)
                        {
                            EditorGUILayout.HelpBox("setting rarity or type to none will make it random", MessageType.Info);
                            modifier.itemType = (AttachmentType)EditorGUILayout.EnumPopup("Item Type", modifier.itemType);
                            modifier.rarity = (Rarity)EditorGUILayout.EnumPopup("Rarity", modifier.rarity);
                            EditorGUILayout.HelpBox("Item is if you want to make and pass a specific item, if not leave it blank and it will generate a random one based on the rarity and type", MessageType.Info);
                            modifier.item = (Attachment)EditorGUILayout.ObjectField("Item", modifier.item, typeof(Attachment), false);
                        }
                        else
                        {
                            modifier.rarity = (Rarity)EditorGUILayout.EnumPopup("Rarity", modifier.rarity);
                            modifier.itemType = (AttachmentType)EditorGUILayout.EnumPopup("Item Type", modifier.itemType);
                            modifier.RandomEquiped = EditorGUILayout.Toggle("Random from Equiped?", modifier.RandomEquiped);
                        }
                        break;
                    case EventModTypes.OPTION:
                        modifier.optionIndex = EditorGUILayout.IntField("Option Index", modifier.optionIndex);
                        modifier.optionText = EditorGUILayout.TextField("Option Text", modifier.optionText);
                        if (modifier.modifiers == null)     modifier.modifiers = new EventMods();
                        if (modifier.modifiers.eventModifier == null)   modifier.modifiers.eventModifier = new List<EventModifier>();
                        EditorGUILayout.LabelField("Modifiers");
                        for (int k = 0; k < modifier.modifiers.eventModifier.Count; k++)
                        {
                            EditorGUILayout.BeginHorizontal();
                            EditorGUILayout.LabelField($"Modifier {k + 1}");
                            if (GUILayout.Button("Remove"))
                            {
                                modifier.modifiers.eventModifier.RemoveAt(k);
                                k--;
                                continue;
                            }
                            EditorGUILayout.EndHorizontal();
                            var modifierModifiers = modifier.modifiers.eventModifier[k];
                            modifierModifiers.type = (EventModTypes)EditorGUILayout.EnumPopup("Type", modifierModifiers.type);
                            // You can add more fields here based on the type of modifier
                        }
                        if (GUILayout.Button("Add Modifier"))
                        {
                            modifier.modifiers.eventModifier.Add(new EventModifier());
                        }
                        break;
                    case EventModTypes.EVENTTEXT:
                        modifier.newEventText = EditorGUILayout.TextField("New Event Text", modifier.newEventText);
                        break;
                    case EventModTypes.EVENT:
                        modifier.newEvent = (EventForRoom)EditorGUILayout.ObjectField("New Event", modifier.newEvent, typeof(EventForRoom), false);
                        break;
                    case EventModTypes.SCENES:
                        EditorGUILayout.HelpBox("Scens should be added at the end and if you have a scene you should not have a leave", MessageType.Warning);
                        modifier.newScene = (RoomType)EditorGUILayout.EnumPopup("New Scene", modifier.newScene);
                        break;
                    case EventModTypes.ENEMYMOD:
                        modifier.canBeFound = EditorGUILayout.Toggle("Can be found Now?", modifier.canBeFound);
                        if (!modifier.canBeFound)
                        {
                            modifier.isAdding = EditorGUILayout.Toggle("Add/Take", modifier.isAdding);
                            if (modifier.isAdding)
                            {
                                modifier.isPerm = EditorGUILayout.Toggle("Permanently added or Taken", modifier.isPerm);
                                if (!modifier.isPerm)
                                {
                                    modifier.howManyFlors = EditorGUILayout.IntField("How many floors till it is Removed?", modifier.howManyFlors);
                                }
                            }
                            else
                            {
                                modifier.isPerm = EditorGUILayout.Toggle("Will make it so that the mod can not be found", modifier.isPerm);
                            }
                        }
                        modifier.mod = (MonoBehaviour)EditorGUILayout.ObjectField("Modifier", modifier.mod, typeof(MonoBehaviour), false);
                        break;
                    case EventModTypes.TIME:
                        modifier.timeChange = EditorGUILayout.FloatField("Time Change Amount", modifier.timeChange);
                        modifier.timeChangeIsPos = EditorGUILayout.Toggle("Positive/Negative", modifier.timeChangeIsPos);
                        break;
                    default:
                        break;
                }

                if (GUILayout.Button("Remove Modifier"))
                {
                    script.eventMods[i].eventModifier.RemoveAt(j);
                    j--;
                    continue;
                }
                EditorGUILayout.EndVertical();
            }

            if (GUILayout.Button("Remove Option"))
            {
                script.options.RemoveAt(i);
                script.eventMods.RemoveAt(i);
            }
            EditorGUILayout.EndVertical();
        }
        if (GUI.changed)
        {
            EditorUtility.SetDirty(script);
        }
    }
}
#endif