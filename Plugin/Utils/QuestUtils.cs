using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using DynamicMaps.Data;
using EFT;
using EFT.Interactive;
using EFT.Quests;
using UnityEngine;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace DynamicMaps.Utils
{
    // NOTE: Most of this is adapted from work done for Prop's GTFO mod (https://github.com/dvize/GTFO)
    // this likely does not count as a "substantial portion" of the software
    // under MIT license (https://github.com/dvize/GTFO/blob/master/LICENSE.txt)
    public static class QuestUtils
    {
        // TODO: move to config
        private const string _questCategory = "Quest";
        private const string _questImagePath = "Markers/quest.png";
        private static Vector2 _questPivot = new Vector2(0.5f, 0f);
        private static Color _questColor = Color.green;
        //

        public static List<TriggerWithId> TriggersWithIds;
        public static List<LootItem> QuestItems;

        internal static void TryCaptureQuestData()
        {
            var gameWorld = Singleton<GameWorld>.Instance;

            if (TriggersWithIds == null)
            {
                TriggersWithIds = UnityEngine.Object.FindObjectsOfType<TriggerWithId>().ToList();
            }

            if (QuestItems == null)
            {
                QuestItems = [];
                foreach (var lootItem in gameWorld.LootItems._iteration)
                {
                    if (lootItem?.Item is { QuestItem: true })
                    {
                        QuestItems.Add(lootItem);
                    }
                }
            }
        }

        internal static void DiscardQuestData()
        {
            if (TriggersWithIds != null)
            {
                TriggersWithIds.Clear();
                TriggersWithIds = null;
            }

            if (QuestItems != null)
            {
                QuestItems.Clear();
                QuestItems = null;
            }
        }

        internal static IEnumerable<MapMarkerDef> GetMarkerDefsForPlayer(Player player)
        {
            if (TriggersWithIds == null || QuestItems == null)
            {
                Plugin.Log.LogWarning($"TriggersWithIds null: {TriggersWithIds == null} or QuestItems null: {QuestItems == null}");
                return null;
            }

            var markers = new List<MapMarkerDef>();

            var quests = GetIncompleteQuests(player);
            foreach (var quest in quests)
            {
                markers.AddRange(GetMarkerDefsForQuest(player, quest));
            }

            return markers;
        }

        internal static IEnumerable<MapMarkerDef> GetMarkerDefsForQuest(Player player, QuestStatusData quest)
        {
            var markers = new List<MapMarkerDef>();

            var conditions = GetIncompleteQuestConditions(player, quest);
            foreach (var condition in conditions)
            {
                var questName = quest.Template.NameLocaleKey.BSGLocalized();

                var positions = GetPositionsForCondition(condition);
                foreach (var position in positions)
                {
                    var isDuplicate = false;

                    // check against previously created markers for duplicate position
                    foreach (var marker in markers)
                    {
                        if (MathUtils.ApproxEquals(marker.Position.x, position.x)
                         && MathUtils.ApproxEquals(marker.Position.y, position.y)
                         && MathUtils.ApproxEquals(marker.Position.z, position.z))
                        {
                            isDuplicate = true;
                            break;
                        }
                    }

                    if (isDuplicate)
                    {
                        continue;
                    }

                    markers.Add(CreateQuestMapMarkerDef(position, questName));
                }
            }

            return markers;
        }

        // an IL2CPP object only knows its declared class, so C#'s "switch (condition)" would never match
        private static IEnumerable<Vector3> GetPositionsForCondition(Condition condition)
        {
            if (Il2.Is<ConditionZone>(condition, out var zoneCondition))
            {
                return GetPositionsForZoneIds(zoneCondition.zoneIds);
            }

            if (Il2.Is<ConditionLaunchFlare>(condition, out var flareCondition))
            {
                return GetPositionsForZoneId(flareCondition.zoneID);
            }

            if (Il2.Is<ConditionVisitPlace>(condition, out var place))
            {
                return GetPositionsForZoneId(place.target);
            }

            if (Il2.Is<ConditionInZone>(condition, out var inZone))
            {
                return GetPositionsForZoneIds(inZone.zoneIds);
            }

            if (Il2.Is<ConditionFindItem>(condition, out var findItemCondition))
            {
                return GetPositionsForQuestItems(findItemCondition.target);
            }

            if (Il2.Is<ConditionExitName>(condition, out var exitCondition))
            {
                return Singleton<GameWorld>.Instance.ExfiltrationController.ExfiltrationPoints
                    .Where(e => e.Settings.Name.ToString() == exitCondition.exitName)
                    .Take(1)
                    .Select(e => MathUtils.ConvertToMapPosition(e.transform));
            }

            if (Il2.Is<ConditionCounterCreator>(condition, out var conditionCreator))
            {
                // this will recurse back into this method
                return GetPositionsForConditionCreator(conditionCreator);
            }

            return [];
        }

        private static IEnumerable<Vector3> GetPositionsForConditionCreator(ConditionCounterCreator conditionCreator)
        {
            var positions = new List<Vector3>();
            foreach (var condition in conditionCreator._templateConditions.Conditions.ToManagedList())
            {
                positions.AddRange(GetPositionsForCondition(condition));
            }

            return positions;
        }

        private static IEnumerable<Vector3> GetPositionsForZoneIds(IEnumerable<string> zoneIds)
        {
            return zoneIds?.SelectMany(GetPositionsForZoneId) ?? [];
        }

        private static IEnumerable<Vector3> GetPositionsForZoneId(string zoneId)
        {
            return TriggersWithIds
                .Where(zone => zone != null && zone.Id == zoneId)
                .Select(zone => MathUtils.ConvertToMapPosition(zone.transform.position));
        }

        private static IEnumerable<Vector3> GetPositionsForQuestItems(IEnumerable<string> questItemIds)
        {
            return questItemIds.SelectMany(id => QuestItems
                .Where(item => item != null && item.TemplateId.ToString() == id)
                .Select(item => MathUtils.ConvertToMapPosition(item.transform.position)));
        }

        private static IEnumerable<Condition> GetIncompleteQuestConditions(Player player, QuestStatusData quest)
        {
            if (quest?.Template?.Conditions == null)
            {
                Plugin.Log.LogError($"GetIncompleteQuestConditions: quest.Template.Conditions is null, skipping quest");
                yield break;
            }

            if (!quest.Template.Conditions.TryGetValue(EQuestStatus.AvailableForFinish, out var conditions) || conditions == null)
            {
                Plugin.Log.LogError($"Quest {quest.Template.NameLocaleKey.BSGLocalized()} doesn't have conditions marked AvailableForFinish, skipping it");
                yield break;
            }

            foreach (var condition in conditions.ToManagedList())
            {
                if (condition == null)
                {
                    Plugin.Log.LogWarning($"Quest {quest.Template.NameLocaleKey.BSGLocalized()} has null condition, skipping it");
                    continue;
                }

                // filter out completed conditions
                if (IsConditionCompleted(player, quest, condition))
                {
                    continue;
                }

                yield return condition;
            }
        }

        private static IEnumerable<QuestStatusData> GetIncompleteQuests(Player player)
        {
            var questController = player.QuestController;
            if (questController == null)
            {
                Plugin.Log.LogError($"Not able to get quests for player: {player.Id}, questController is null");
                yield break;
            }

            var quests = questController.Quests;
            if (quests == null)
            {
                Plugin.Log.LogError($"Not able to get quests for player: {player.Id}, quests is null");
                yield break;
            }

            var questsList = quests._questsData;
            if (questsList == null)
            {
                Plugin.Log.LogError($"Not able to get quests for player: {player.Id}, questsList is null");
                yield break;
            }

            foreach (var quest in questsList)
            {
                if (quest?.Template?.Conditions == null)
                {
                    continue;
                }

                if (quest.Status != EQuestStatus.Started)
                {
                    continue;
                }

                yield return quest;
            }
        }

        private static bool IsConditionCompleted(Player player, QuestStatusData questData, Condition condition)
        {
            // CompletedConditions is inaccurate (it doesn't reset when some quests do on death)
            // and also does not contain optional objectives, need to recheck if something is in there
            if (condition.IsNecessary && !questData.CompletedConditions.Contains(condition.id))
            {
                return false;
            }

            var questController = player.QuestController;
            if (questController == null)
            {
                return false;
            }

            var quests = questController.Quests;
            if (quests == null)
            {
                return false;
            }

            var quest = quests.GetConditional(questData.Id);
            if (quest == null)
            {
                return false;
            }

            return quest.IsConditionDone(condition);
        }

        private static MapMarkerDef CreateQuestMapMarkerDef(Vector3 position, string questName)
        {
            return new MapMarkerDef
            {
                Category = _questCategory,
                Color = _questColor,
                ImagePath = _questImagePath,
                Position = position,
                Pivot = _questPivot,
                Text = questName
            };
        }
    }
}
