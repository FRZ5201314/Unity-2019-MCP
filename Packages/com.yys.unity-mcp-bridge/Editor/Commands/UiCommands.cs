using System;
using System.Collections.Generic;
using System.Reflection;
using UnityMcp.Models;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityMcp.Utils;

namespace UnityMcp.Commands
{
    public static class UiCommands
    {
        public static object Create(Dictionary<string, object> parameters)
        {
            var type = ParamUtil.RequiredString(parameters, "type");
            var name = ParamUtil.Get<string>(parameters, "name", null);
            var text = ParamUtil.Get(parameters, "text", "Button");

            var parentPath = ParamUtil.Get<string>(parameters, "parentPath", null);
            var parentInstanceId = ParamUtil.Get(parameters, "parentInstanceId", 0);
            GameObject parent = null;
            if (!string.IsNullOrEmpty(parentPath) || parentInstanceId != 0)
            {
                parent = GameObjectPathUtil.ResolveOptional(parameters, "parentPath", "parentInstanceId");
                if (parent == null)
                {
                    throw new McpNotFoundException(
                        "OBJECT_NOT_FOUND",
                        "Parent GameObject not found: " + (string.IsNullOrEmpty(parentPath) ? "instanceId=" + parentInstanceId : parentPath),
                        null);
                }
            }

            GameObject createdGo;
            switch (type.ToLowerInvariant())
            {
                case "canvas":
                    createdGo = CreateCanvas(name);
                    if (parent != null)
                    {
                        createdGo.transform.SetParent(parent.transform, false);
                    }
                    break;
                case "button":
                    createdGo = CreateButton(name, parent, text);
                    break;
                case "text":
                    createdGo = CreateText(name, parent, text);
                    break;
                case "image":
                    createdGo = CreateImage(name, parent);
                    break;
                case "panel":
                    createdGo = CreatePanel(name, parent);
                    break;
                default:
                    throw new ArgumentException("Unsupported UI type: " + type + ". Expected Canvas, Button, Text, Image, Panel.");
            }

            Undo.RegisterCreatedObjectUndo(createdGo, "MCP Create UI " + type);
            EditorSceneManager.MarkSceneDirty(createdGo.scene);
            Selection.activeGameObject = createdGo;

            return DtoUtil.ToGameObjectDto(createdGo);
        }

        private static T FindSceneObjectOfType<T>() where T : Component
        {
            var objects = Resources.FindObjectsOfTypeAll<T>();
            foreach (var obj in objects)
            {
                if (obj != null && obj.gameObject.scene.IsValid())
                {
                    return obj;
                }
            }

            return null;
        }

        private static void EnsureEventSystem()
        {
            if (FindSceneObjectOfType<EventSystem>() != null)
            {
                return;
            }

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();

            // 新输入系统存在时优先使用 InputSystemUIInputModule，避免 StandaloneInputModule 报错。
            var inputSystemModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModuleType != null)
            {
                try
                {
                    eventSystemGo.AddComponent(inputSystemModuleType);
                }
                catch
                {
                    eventSystemGo.AddComponent<StandaloneInputModule>();
                }
            }
            else
            {
                eventSystemGo.AddComponent<StandaloneInputModule>();
            }

            Undo.RegisterCreatedObjectUndo(eventSystemGo, "MCP Create EventSystem");
        }

        private static Canvas FindOrCreateCanvas(GameObject parent)
        {
            if (parent != null)
            {
                var canvasInParent = parent.GetComponentInParent<Canvas>();
                if (canvasInParent != null)
                {
                    return canvasInParent;
                }
            }

            var activeCanvas = FindSceneObjectOfType<Canvas>();
            if (activeCanvas != null)
            {
                return activeCanvas;
            }

            return CreateCanvas("Canvas").GetComponent<Canvas>();
        }

        private static GameObject CreateCanvas(string name)
        {
            var go = new GameObject(string.IsNullOrEmpty(name) ? "Canvas" : name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static GameObject CreateButton(string name, GameObject parent, string buttonText)
        {
            EnsureEventSystem();

            var canvas = FindOrCreateCanvas(parent);
            var actualParent = parent ?? canvas.gameObject;

            var buttonGo = new GameObject(string.IsNullOrEmpty(name) ? "Button" : name);
            buttonGo.transform.SetParent(actualParent.transform, false);

            var rect = buttonGo.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160, 40);

            var image = buttonGo.AddComponent<Image>();
            image.color = Color.white;

            var button = buttonGo.AddComponent<Button>();
            button.targetGraphic = image;

            var textGo = CreateText("Text", buttonGo, buttonText);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            return buttonGo;
        }

        private static GameObject CreateText(string name, GameObject parent, string content)
        {
            var canvas = FindOrCreateCanvas(parent);
            var actualParent = parent ?? canvas.gameObject;

            var textGo = new GameObject(string.IsNullOrEmpty(name) ? "Text" : name);
            textGo.transform.SetParent(actualParent.transform, false);

            var rect = textGo.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160, 40);

            var tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
            if (tmpType != null && HasTmpDefaultFont())
            {
                var tmp = textGo.AddComponent(tmpType);
                tmpType.GetProperty("text")?.SetValue(tmp, content, null);
                tmpType.GetProperty("color")?.SetValue(tmp, Color.black, null);

                var alignmentProperty = tmpType.GetProperty("alignment");
                if (alignmentProperty != null)
                {
                    try
                    {
                        alignmentProperty.SetValue(tmp, Enum.Parse(alignmentProperty.PropertyType, "Center"), null);
                    }
                    catch
                    {
                        // 不同 TMP 版本的枚举名称可能不同，忽略即可。
                    }
                }
            }
            else
            {
                // TMP Essentials 未导入时回退到 UGUI Text，避免文字不可见。
                var legacyText = textGo.AddComponent<Text>();
                legacyText.text = content;
                legacyText.color = Color.black;
                legacyText.alignment = TextAnchor.MiddleCenter;
            }

            return textGo;
        }

        private static bool HasTmpDefaultFont()
        {
            try
            {
                var settingsType = Type.GetType("TMPro.TMP_Settings, Unity.TextMeshPro");
                if (settingsType == null)
                {
                    return false;
                }

                var property = settingsType.GetProperty("defaultFontAsset", BindingFlags.Public | BindingFlags.Static);
                return property != null && property.GetValue(null, null) != null;
            }
            catch
            {
                return false;
            }
        }

        private static GameObject CreateImage(string name, GameObject parent)
        {
            var canvas = FindOrCreateCanvas(parent);
            var actualParent = parent ?? canvas.gameObject;

            var imageGo = new GameObject(string.IsNullOrEmpty(name) ? "Image" : name);
            imageGo.transform.SetParent(actualParent.transform, false);

            var rect = imageGo.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(100, 100);

            imageGo.AddComponent<Image>();
            return imageGo;
        }

        private static GameObject CreatePanel(string name, GameObject parent)
        {
            var canvas = FindOrCreateCanvas(parent);
            var actualParent = parent ?? canvas.gameObject;

            var panelGo = new GameObject(string.IsNullOrEmpty(name) ? "Panel" : name);
            panelGo.transform.SetParent(actualParent.transform, false);

            var rect = panelGo.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;

            var image = panelGo.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.39f);

            return panelGo;
        }
    }
}
