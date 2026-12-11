using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Life.Application;
using Life.Domain.Events;
using Life.Infrastructure.Json;

namespace Life.Infrastructure.Catalog
{
    /// <summary>
    /// Parses GameCatalog from JSON files (disk) or raw JSON strings (Android StreamingAssets via UnityWebRequest).
    /// </summary>
    public sealed class FileCatalogRepository : ICatalogRepository
    {
        private readonly string _catalogDirectory;

        public FileCatalogRepository(string catalogDirectory)
        {
            _catalogDirectory = catalogDirectory;
        }

        public GameCatalog LoadCatalog()
        {
            string manifestJson = File.ReadAllText(Path.Combine(_catalogDirectory, "catalog-manifest.json"), Encoding.UTF8);
            string locationsJson = File.ReadAllText(Path.Combine(_catalogDirectory, "locations.json"), Encoding.UTF8);
            string npcsJson = File.ReadAllText(Path.Combine(_catalogDirectory, "npcs.json"), Encoding.UTF8);
            string activitiesJson = File.ReadAllText(Path.Combine(_catalogDirectory, "activities.json"), Encoding.UTF8);
            string eventsJson = File.ReadAllText(Path.Combine(_catalogDirectory, "events.json"), Encoding.UTF8);
            return ParseFromJsonStrings(manifestJson, locationsJson, npcsJson, activitiesJson, eventsJson);
        }

        public static GameCatalog ParseFromJsonStrings(
            string manifestJson,
            string locationsJson,
            string npcsJson,
            string activitiesJson,
            string eventsJson)
        {
            GameCatalog catalog = new GameCatalog();

            Dictionary<string, object> manifest = SimpleJson.AsDict(SimpleJson.Parse(manifestJson));
            catalog.CatalogVersion = SimpleJson.GetString(manifest, "catalogVersion", "0.1.0");
            catalog.SchemaVersion = SimpleJson.GetInt(manifest, "schemaVersion", 1);

            List<object> locList = SimpleJson.AsList(SimpleJson.Parse(locationsJson));
            if (locList != null)
            {
                for (int i = 0; i < locList.Count; i++)
                {
                    Dictionary<string, object> d = SimpleJson.AsDict(locList[i]);
                    if (d == null) continue;
                    catalog.Locations.Add(new LocationBlueprint
                    {
                        Id = SimpleJson.GetString(d, "id", string.Empty),
                        DisplayName = SimpleJson.GetString(d, "displayName", string.Empty),
                        Description = SimpleJson.GetString(d, "description", string.Empty),
                        SceneId = SimpleJson.GetString(d, "sceneId", "Neighborhood"),
                        GridX = SimpleJson.GetInt(d, "gridX", 0),
                        GridY = SimpleJson.GetInt(d, "gridY", 0),
                        MinAge = SimpleJson.GetInt(d, "minAge", 0),
                        IsInterior = SimpleJson.GetBool(d, "isInterior", false)
                    });
                }
            }

            List<object> npcList = SimpleJson.AsList(SimpleJson.Parse(npcsJson));
            if (npcList != null)
            {
                for (int i = 0; i < npcList.Count; i++)
                {
                    Dictionary<string, object> d = SimpleJson.AsDict(npcList[i]);
                    if (d == null) continue;
                    catalog.Npcs.Add(new NpcBlueprint
                    {
                        Id = SimpleJson.GetString(d, "id", string.Empty),
                        Name = SimpleJson.GetString(d, "name", string.Empty),
                        Role = SimpleJson.GetString(d, "role", "friend"),
                        RelationshipType = SimpleJson.GetString(d, "relationshipType", "friend"),
                        InitialAgeYears = SimpleJson.GetInt(d, "initialAgeYears", 6),
                        InitialCloseness = SimpleJson.GetInt(d, "initialCloseness", 35),
                        InitialTrust = SimpleJson.GetInt(d, "initialTrust", 35),
                        HomeLocationId = SimpleJson.GetString(d, "homeLocationId", "neighborhood"),
                        Occupation = SimpleJson.GetString(d, "occupation", "Học sinh"),
                        InitialGoal = SimpleJson.GetString(d, "initialGoal", "Học tập"),
                        Knowledge = SimpleJson.GetInt(d, "knowledge", 40),
                        CareerSkill = SimpleJson.GetInt(d, "careerSkill", 20),
                        Social = SimpleJson.GetInt(d, "social", 40),
                        Curiosity = SimpleJson.GetInt(d, "curiosity", 60),
                        Persistence = SimpleJson.GetInt(d, "persistence", 60),
                        BaseIndex = SimpleJson.GetInt(d, "baseIndex", 0),
                        HairIndex = SimpleJson.GetInt(d, "hairIndex", 0),
                        OutfitIndex = SimpleJson.GetInt(d, "outfitIndex", 0)
                    });
                }
            }

            List<object> actList = SimpleJson.AsList(SimpleJson.Parse(activitiesJson));
            if (actList != null)
            {
                for (int i = 0; i < actList.Count; i++)
                {
                    Dictionary<string, object> d = SimpleJson.AsDict(actList[i]);
                    if (d == null) continue;
                    ActivityTemplate act = new ActivityTemplate
                    {
                        Id = SimpleJson.GetString(d, "id", string.Empty),
                        Label = SimpleJson.GetString(d, "label", string.Empty),
                        Description = SimpleJson.GetString(d, "description", string.Empty),
                        LocationId = SimpleJson.GetString(d, "locationId", string.Empty),
                        ApCost = SimpleJson.GetInt(d, "apCost", 1),
                        CashCostVnd = SimpleJson.GetLong(d, "cashCostVnd", 0L),
                        MinAge = SimpleJson.GetInt(d, "minAge", 6),
                        MaxAge = SimpleJson.GetInt(d, "maxAge", 80),
                        TargetNpcId = SimpleJson.GetString(d, "targetNpcId", string.Empty),
                        TriggerEventTag = SimpleJson.GetString(d, "triggerEventTag", string.Empty)
                    };
                    object condObj;
                    if (d.TryGetValue("conditions", out condObj) && condObj != null)
                    {
                        act.Conditions = ParseCondition(SimpleJson.AsDict(condObj));
                    }
                    object effObj;
                    if (d.TryGetValue("effects", out effObj))
                    {
                        ParseEffectList(SimpleJson.AsList(effObj), act.Effects);
                    }
                    catalog.Activities.Add(act);
                }
            }

            List<object> evList = SimpleJson.AsList(SimpleJson.Parse(eventsJson));
            if (evList != null)
            {
                for (int i = 0; i < evList.Count; i++)
                {
                    Dictionary<string, object> d = SimpleJson.AsDict(evList[i]);
                    if (d == null) continue;
                    EventTemplate ev = new EventTemplate
                    {
                        Id = SimpleJson.GetString(d, "id", string.Empty),
                        SchemaVersion = SimpleJson.GetInt(d, "schemaVersion", 1),
                        Category = SimpleJson.GetString(d, "category", "general"),
                        MinAge = SimpleJson.GetInt(d, "minAge", 6),
                        MaxAge = SimpleJson.GetInt(d, "maxAge", 80),
                        BaseWeight = SimpleJson.GetInt(d, "baseWeight", 10),
                        CooldownTicks = SimpleJson.GetInt(d, "cooldownTicks", 4),
                        MaxOccurrences = SimpleJson.GetInt(d, "maxOccurrences", 0),
                        Priority = SimpleJson.GetString(d, "priority", "normal"),
                        IsMandatory = SimpleJson.GetBool(d, "isMandatory", false),
                        Title = SimpleJson.GetString(d, "title", string.Empty),
                        Description = SimpleJson.GetString(d, "description", string.Empty)
                    };

                    object actorsObj;
                    if (d.TryGetValue("actors", out actorsObj))
                    {
                        List<object> actors = SimpleJson.AsList(actorsObj);
                        if (actors != null)
                        {
                            for (int a = 0; a < actors.Count; a++)
                            {
                                Dictionary<string, object> ad = SimpleJson.AsDict(actors[a]);
                                if (ad == null) continue;
                                ev.Actors.Add(new ActorSlotDefinition
                                {
                                    Slot = SimpleJson.GetString(ad, "slot", string.Empty),
                                    Relationship = SimpleJson.GetString(ad, "relationship", "any"),
                                    Role = SimpleJson.GetString(ad, "role", string.Empty)
                                });
                            }
                        }
                    }

                    object condObj;
                    if (d.TryGetValue("conditions", out condObj) && condObj != null)
                    {
                        ev.Conditions = ParseCondition(SimpleJson.AsDict(condObj));
                    }

                    object choicesObj;
                    if (d.TryGetValue("choices", out choicesObj))
                    {
                        List<object> choices = SimpleJson.AsList(choicesObj);
                        if (choices != null)
                        {
                            for (int c = 0; c < choices.Count; c++)
                            {
                                Dictionary<string, object> cd = SimpleJson.AsDict(choices[c]);
                                if (cd == null) continue;
                                EventChoiceDefinition ch = new EventChoiceDefinition
                                {
                                    Id = SimpleJson.GetString(cd, "id", string.Empty),
                                    Label = SimpleJson.GetString(cd, "label", string.Empty),
                                    UnavailableReason = SimpleJson.GetString(cd, "unavailableReason", string.Empty)
                                };
                                object reqObj;
                                if (cd.TryGetValue("requires", out reqObj) && reqObj != null)
                                {
                                    ch.Requires = ParseCondition(SimpleJson.AsDict(reqObj));
                                }
                                object cEffObj;
                                if (cd.TryGetValue("effects", out cEffObj))
                                {
                                    ParseEffectList(SimpleJson.AsList(cEffObj), ch.Effects);
                                }
                                ev.Choices.Add(ch);
                            }
                        }
                    }

                    object tagsObj;
                    if (d.TryGetValue("tags", out tagsObj))
                    {
                        List<object> tags = SimpleJson.AsList(tagsObj);
                        if (tags != null)
                        {
                            for (int t = 0; t < tags.Count; t++)
                            {
                                if (tags[t] != null) ev.Tags.Add(tags[t].ToString());
                            }
                        }
                    }

                    catalog.Events.Add(ev);
                }
            }

            return catalog;
        }

        private static ConditionDefinition ParseCondition(Dictionary<string, object> d)
        {
            if (d == null) return null;

            // Support shorthand {"all": [...]}, {"any": [...]}, {"not": {...}} matching GDD Section 6.1
            object sub;
            if (d.TryGetValue("all", out sub))
            {
                ConditionDefinition c = new ConditionDefinition { Type = "all" };
                List<object> list = SimpleJson.AsList(sub);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++) c.Children.Add(ParseCondition(SimpleJson.AsDict(list[i])));
                }
                return c;
            }
            if (d.TryGetValue("any", out sub))
            {
                ConditionDefinition c = new ConditionDefinition { Type = "any" };
                List<object> list = SimpleJson.AsList(sub);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++) c.Children.Add(ParseCondition(SimpleJson.AsDict(list[i])));
                }
                return c;
            }
            if (d.TryGetValue("not", out sub))
            {
                ConditionDefinition c = new ConditionDefinition { Type = "not" };
                c.Children.Add(ParseCondition(SimpleJson.AsDict(sub)));
                return c;
            }

            return new ConditionDefinition
            {
                Type = SimpleJson.GetString(d, "type", string.Empty),
                Stat = SimpleJson.GetString(d, "stat", string.Empty),
                Slot = SimpleJson.GetString(d, "slot", string.Empty),
                Key = SimpleJson.GetString(d, "key", string.Empty),
                Field = SimpleJson.GetString(d, "field", string.Empty),
                LocationId = SimpleJson.GetString(d, "locationId", string.Empty),
                Value = SimpleJson.GetLong(d, "value", 0L)
            };
        }

        private static void ParseEffectList(List<object> list, List<EffectDefinition> target)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                EffectDefinition e = ParseEffect(SimpleJson.AsDict(list[i]));
                if (e != null) target.Add(e);
            }
        }

        private static EffectDefinition ParseEffect(Dictionary<string, object> d)
        {
            if (d == null) return null;
            EffectDefinition eff = new EffectDefinition
            {
                Type = SimpleJson.GetString(d, "type", string.Empty),
                Stat = SimpleJson.GetString(d, "stat", string.Empty),
                Target = SimpleJson.GetString(d, "target", string.Empty),
                Field = SimpleJson.GetString(d, "field", string.Empty),
                Tag = SimpleJson.GetString(d, "tag", string.Empty),
                Key = SimpleJson.GetString(d, "key", string.Empty),
                Title = SimpleJson.GetString(d, "title", string.Empty),
                Text = SimpleJson.GetString(d, "text", string.Empty),
                Category = SimpleJson.GetString(d, "category", string.Empty),
                Delta = SimpleJson.GetInt(d, "delta", 0),
                AmountVnd = SimpleJson.GetLong(d, "amountVnd", 0L),
                Valence = SimpleJson.GetInt(d, "valence", 0),
                Importance = SimpleJson.GetInt(d, "importance", 0),
                DelayTicks = SimpleJson.GetInt(d, "delayTicks", 0),
                ExpiryTicks = SimpleJson.GetInt(d, "expiryTicks", 0),
                RequiredFlag = SimpleJson.GetString(d, "requiredFlag", string.Empty),
                RequiredMemoryTag = SimpleJson.GetString(d, "requiredMemoryTag", string.Empty),
                MinRelationshipTrust = SimpleJson.GetInt(d, "minRelationshipTrust", 0)
            };

            object nested;
            if (d.TryGetValue("effect", out nested) && nested != null)
            {
                eff.NestedEffect = ParseEffect(SimpleJson.AsDict(nested));
            }
            return eff;
        }
    }
}
