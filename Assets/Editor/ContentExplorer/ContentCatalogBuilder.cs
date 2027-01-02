using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tatica.Battle.Bootstrap;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Effects.Infrastructure;
using Tatica.Content.Skills;
using Tatica.Content.Skills.Infrastructure;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>
    /// 프로젝트의 에셋 참조와 Bootstrap 등록 목록에서 콘텐츠 목록을 만든다. 씬을 열거나 에셋을 고치지 않는다.
    /// 프로젝트 전체를 읽으므로 프로젝트가 바뀌었을 때만 부른다.
    /// </summary>
    public sealed class ContentCatalogBuilder
    {
        private static readonly string[] Roots = { ContentFolders.Game, ContentFolders.Scenes, ContentFolders.Tests };

        private static readonly string[] AssemblyExtensions = { ".asmdef", ".asmref" };

        /// <summary>
        /// 본문이 YAML이라 열지 않고 참조를 읽을 수 있는 형식. 가리키는 파일이 있는지만 보므로 파일 안의 스프라이트 조각이
        /// 사라진 경우는 찾지 못한다. UXML과 USS의 참조는 읽지 않는다.
        /// </summary>
        private static readonly string[] TextExtensions =
        {
            ".unity", ".prefab", ".controller", ".overrideController", ".anim", ".mat",
        };

        private readonly IReadOnlyList<SkillRegistration> _skills;
        private readonly IReadOnlyList<SynergyRegistration> _synergies;
        private readonly Dictionary<string, ContentItem> _items = new Dictionary<string, ContentItem>();
        private readonly List<ContentLink> _links = new List<ContentLink>();
        private readonly Dictionary<string, ContentItem> _sourcesByTypeName = new Dictionary<string, ContentItem>();
        private readonly Dictionary<ContentItem, HashSet<string>> _namesBySource = new Dictionary<ContentItem, HashSet<string>>();

        private ContentCatalogBuilder(
            IReadOnlyList<SkillRegistration> skills, IReadOnlyList<SynergyRegistration> synergies)
        {
            _skills = skills;
            _synergies = synergies;
        }

        /// <summary>현재 프로젝트와 전장이 실제로 쓰는 등록 목록으로 만든다.</summary>
        public static ContentCatalog Build()
        {
            return Build(BattleSkills.Registrations, BattleSynergies.Registrations);
        }

        public static ContentCatalog Build(
            IReadOnlyList<SkillRegistration> skills, IReadOnlyList<SynergyRegistration> synergies)
        {
            return new ContentCatalogBuilder(skills, synergies).Create();
        }

        private ContentCatalog Create()
        {
            string[] paths = AssetDatabase.GetAllAssetPaths()
                .Where(path => Roots.Any(root => path.StartsWith(root, StringComparison.Ordinal)))
                .Where(path => !AssetDatabase.IsValidFolder(path) && !AssemblyExtensions.Contains(Path.GetExtension(path)))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            var definitions = new List<(ContentItem item, ScriptableObject asset)>();
            foreach (string path in paths)
            {
                ScriptableObject asset = Path.GetExtension(path) == ".asset"
                    ? AssetDatabase.LoadAssetAtPath<ScriptableObject>(path)
                    : null;
                ContentItem item = asset != null ? CreateDefinition(path, asset) : CreateFile(path);
                _items.Add(item.Guid, item);
                if (asset != null)
                {
                    definitions.Add((item, asset));
                }
                else
                {
                    ReadFile(item);
                }
            }

            foreach ((ContentItem item, ScriptableObject asset) in definitions)
            {
                LinkFields(item, asset);
                LinkImplementation(item, asset);
            }
            foreach (ContentItem item in _items.Values.Where(HasTextReferences).ToArray())
            {
                LinkText(item);
            }
            LinkCodeUsers();
            return new ContentCatalog(_items.Values, _links);
        }

        private static ContentItem CreateDefinition(string path, ScriptableObject asset)
        {
            using (var fields = new SerializedObject(asset))
            {
                SerializedProperty id = fields.FindProperty("id") ?? fields.FindProperty("battlefieldId");
                return new ContentItem(
                    AssetDatabase.AssetPathToGUID(path), path, GetKind(asset), ReadDisplayName(asset, fields), id?.intValue);
            }
        }

        /// <summary>출전 구성에는 이름이 없어 유닛의 이름을 쓴다.</summary>
        private static string ReadDisplayName(ScriptableObject asset, SerializedObject fields)
        {
            string displayName;
            if (asset is UnitLoadoutAsset loadout)
            {
                displayName = loadout.Unit == null ? null : loadout.Unit.DisplayName;
            }
            else
            {
                SerializedProperty name = fields.FindProperty("displayName") ?? fields.FindProperty("battlefieldName");
                displayName = name?.stringValue;
            }
            return displayName;
        }

        private static ContentKind GetKind(ScriptableObject asset)
        {
            return asset switch
            {
                SummonerAsset _ => ContentKind.Summoner,
                SummonerLoadoutAsset _ => ContentKind.SummonerLoadout,
                UnitLoadoutAsset _ => ContentKind.Loadout,
                UnitAsset _ => ContentKind.Unit,
                SkillAsset _ => ContentKind.Skill,
                SynergyAsset _ => ContentKind.Synergy,
                StatusEffectAsset _ => ContentKind.StatusEffect,
                UnitStatTableAsset _ => ContentKind.StatTable,
                RoleGroupAsset _ => ContentKind.RoleGroup,
                SummonTraitRegistry _ => ContentKind.TraitRegistry,
                BattlefieldAsset _ => ContentKind.Battlefield,
                _ => ContentKind.Setting,
            };
        }

        private static ContentItem CreateFile(string path)
        {
            ContentKind kind = Path.GetExtension(path) switch
            {
                ".cs" => path.StartsWith(ContentFolders.Tests, StringComparison.Ordinal) ? ContentKind.Test : ContentKind.Code,
                ".unity" => ContentKind.Scene,
                ".prefab" => ContentKind.Prefab,
                _ => ContentKind.Resource,
            };
            return new ContentItem(AssetDatabase.AssetPathToGUID(path), path, kind);
        }

        private void ReadFile(ContentItem item)
        {
            if (item.Kind == ContentKind.Code || item.Kind == ContentKind.Test)
            {
                string source = File.ReadAllText(item.Path);
                _namesBySource.Add(item, ContentFileText.ReadNames(source));
                if (item.Kind == ContentKind.Code)
                {
                    _sourcesByTypeName[$"{ContentFileText.ReadNamespace(source)}.{item.FileName}"] = item;
                }
            }
            else if (Path.GetExtension(item.Path) == ".asset" && AssetDatabase.LoadMainAssetAtPath(item.Path) == null)
            {
                _links.Add(ContentLink.Break(item.Guid, "에셋 형식", "에셋을 정의한 스크립트를 찾을 수 없다."));
            }
        }

        /// <summary>에셋의 참조 필드를 모두 읽는다. 배열의 같은 대상은 사용 위치를 보도록 칸마다 남긴다.</summary>
        private void LinkFields(ContentItem item, ScriptableObject asset)
        {
            using (var fields = new SerializedObject(asset))
            {
                SerializedProperty field = fields.GetIterator();
                while (field.NextVisible(true))
                {
                    if (field.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        bool isScript = field.name == "m_Script";
                        string label = isScript ? "에셋 형식" : field.propertyPath.Replace(".Array.data[", "[");
                        LinkObject(item, label, field);
                    }
                }
            }
        }

        private void LinkObject(ContentItem item, string label, SerializedProperty field)
        {
            if (field.objectReferenceValue != null)
            {
                string path = AssetDatabase.GetAssetPath(field.objectReferenceValue);
                _links.Add(ContentLink.Connect(item.Guid, label, RequireItem(AssetDatabase.AssetPathToGUID(path), path).Guid));
            }
            else if (field.objectReferenceEntityIdValue != EntityId.None)
            {
                _links.Add(ContentLink.Break(item.Guid, label, "가리키던 파일이 없거나 필드와 형식이 다르다."));
            }
            else
            {
                _links.Add(ContentLink.LeaveEmpty(item.Guid, label));
            }
        }

        private void LinkImplementation(ContentItem item, ScriptableObject asset)
        {
            if (asset is SkillAsset skill)
            {
                SkillDefinition definition = ReadDefinition(item, skill.CreateDefinition);
                if (definition != null)
                {
                    SkillRegistration registration = _skills.FirstOrDefault(each => each.BehaviorId == definition.BehaviorId);
                    LinkBehavior(item, definition.BehaviorId, registration?.SkillType);
                    if (registration != null && !registration.DefinitionType.IsInstanceOfType(definition))
                    {
                        _links.Add(ContentLink.Break(item.Guid, $"동작 키 '{definition.BehaviorId}'의 설정",
                            $"구현은 {registration.DefinitionType.Name}을 읽지만 에셋은 {definition.GetType().Name}을 만든다."));
                    }
                }
            }
            else if (asset is SynergyAsset synergy)
            {
                string behaviorId = ReadDefinition(item, synergy.CreateDefinition)?.BehaviorId;
                if (behaviorId != null)
                {
                    SynergyRegistration registration = _synergies.FirstOrDefault(each => each.BehaviorId == behaviorId);
                    LinkBehavior(item, behaviorId, registration?.BehaviorType);
                }
            }
        }

        private T ReadDefinition<T>(ContentItem item, Func<T> create) where T : class
        {
            T definition = null;
            try
            {
                definition = create();
            }
            catch (InvalidOperationException error)
            {
                _links.Add(ContentLink.Break(item.Guid, "설정값", error.Message));
            }
            return definition;
        }

        private void LinkBehavior(ContentItem item, string behaviorId, Type implementation)
        {
            string label = $"동작 키 '{behaviorId}'";
            if (implementation == null)
            {
                _links.Add(ContentLink.Break(item.Guid, label, "Bootstrap 등록 목록에 없는 키다."));
            }
            else if (_sourcesByTypeName.TryGetValue(implementation.FullName, out ContentItem source))
            {
                _links.Add(ContentLink.Connect(item.Guid, label, source.Guid));
            }
            else
            {
                _links.Add(ContentLink.Break(item.Guid, label, $"구현 {implementation.FullName}의 소스 파일을 찾을 수 없다."));
            }
        }

        private static bool HasTextReferences(ContentItem item)
        {
            return Roots.Any(root => item.Path.StartsWith(root, StringComparison.Ordinal))
                && TextExtensions.Contains(Path.GetExtension(item.Path));
        }

        private void LinkText(ContentItem item)
        {
            foreach ((string field, string guid) in ContentFileText.ReadReferences(File.ReadAllText(item.Path)))
            {
                // 지운 파일의 경로도 잠시 남아 있으므로 경로가 나와도 실제로 있는지 확인한다.
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.AssetPathExists(path))
                {
                    if (guid != item.Guid)
                    {
                        _links.Add(ContentLink.Connect(item.Guid, field, RequireItem(guid, path).Guid));
                    }
                }
                else
                {
                    _links.Add(ContentLink.Break(item.Guid, field, $"GUID {guid}인 파일이 없다."));
                }
            }
        }

        /// <summary>항목 전용 코드와 동작 구현의 이름을 쓰는 코드와 시험을 찾는다. 이름만 대조하므로 주석에 나온 이름도 포함한다.</summary>
        private void LinkCodeUsers()
        {
            var implementations = new HashSet<string>(_links
                .Where(link => link.State == ContentLinkState.Connected && _items[link.ToGuid].Kind == ContentKind.Code)
                .Where(link => _items[link.FromGuid].Kind == ContentKind.Skill || _items[link.FromGuid].Kind == ContentKind.Synergy)
                .Select(link => link.ToGuid));
            ContentItem[] targets = _namesBySource.Keys
                .Where(item => item.Kind == ContentKind.Code)
                .Where(item => item.OwnerFolder.Length > 0 || implementations.Contains(item.Guid))
                .ToArray();

            foreach (KeyValuePair<ContentItem, HashSet<string>> source in _namesBySource)
            {
                foreach (ContentItem target in targets)
                {
                    if (target != source.Key && source.Value.Contains(target.FileName))
                    {
                        _links.Add(ContentLink.Connect(source.Key.Guid, $"이름 {target.FileName}", target.Guid));
                    }
                }
            }
        }

        /// <summary>패키지나 다른 폴더의 파일은 참조된 것만 목록에 더한다.</summary>
        private ContentItem RequireItem(string guid, string path)
        {
            if (!_items.TryGetValue(guid, out ContentItem item))
            {
                ContentKind kind = Path.GetExtension(path) == ".cs" ? ContentKind.Code : ContentKind.Resource;
                item = new ContentItem(guid, path, kind);
                _items.Add(guid, item);
            }
            return item;
        }
    }
}
