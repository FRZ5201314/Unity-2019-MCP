using System;
using System.Collections.Generic;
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
            var parentPath = ParamUtil.Get<string>(parameters, "parentPath", null);
            var text = ParamUtil.Get(parameters, "text", "Button");

            GameObject parent = null;
            if (!string.IsNullOrEmpty(parentPath))
            {
                parent = GameObjectPathUtil.Find(parentPath);
                if (parent == null)
                {
                    throw new KeyNotFoundException("Parent GameObject not found: " + parentPath);
                }
            }

            EnsureEventSystem();

            GameObject createdGo = null;
            switch (type.ToLowerInvariant())
            {
                case "canvas":
                    createdGo = CreateCanvas(name);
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

        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
                Undo.RegisterCreatedObjectUndo(esGo, "MCP Create EventSystem");
            }
        }

        private static Canvas FindOrCreateCanvas(GameObject parent)
        {
            if (parent != null)
            {
                var canvasInParent = parent.GetComponentInParent<Canvas>();
                if (canvasInParent != null) return canvasInParent;
            }

            var activeCanvas = UnityEngine.Object.FindObjectOfType<Canvas>();
            if (activeCanvas != null) return activeCanvas;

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
            var canvas = FindOrCreateCanvas(parent);
            var actualParent = parent ?? canvas.gameObject;

            var buttonGo = new GameObject(string.IsNullOrEmpty(name) ? "Button" : name);
            buttonGo.transform.SetParent(actualParent.transform, false);

            var rect = buttonGo.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160, 40);

            var img = buttonGo.AddComponent<Image>();
            img.color = Color.white;

            var btn = buttonGo.AddComponent<Button>();
            btn.targetGraphic = img;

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
            if (tmpType != null)
            {
                var tmp = textGo.AddComponent(tmpType);
                var textProp = tmpType.GetProperty("text");
                textProp?.SetValue(tmp, content, null);

                var colorProp = tmpType.GetProperty("color");
                colorProp?.SetValue(tmp, Color.black, null);
            }
            else
            {
                var legacyText = textGo.AddComponent<Text>();
                legacyText.text = content;
                legacyText.color = Color.black;
                legacyText.alignment = TextAnchor.MiddleCenter;
            }

            return textGo;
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

            var img = panelGo.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.39f);

            return panelGo;
        }
    }
}