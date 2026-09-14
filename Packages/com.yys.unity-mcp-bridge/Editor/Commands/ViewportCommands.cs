using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityMcp.Utils;

namespace UnityMcp.Commands
{
    public static class ViewportCommands
    {
        public static object Screenshot(Dictionary<string, object> parameters)
        {
            var target = ParamUtil.Get(parameters, "target", "SceneView");
            var width = Mathf.Clamp(ParamUtil.Get(parameters, "width", 1280), 128, 3840);
            var height = Mathf.Clamp(ParamUtil.Get(parameters, "height", 720), 128, 2160);
            var includeBase64 = ParamUtil.Get(parameters, "includeBase64", false);

            Camera cam = null;
            if (string.Equals(target, "SceneView", StringComparison.OrdinalIgnoreCase))
            {
                var sceneView = SceneView.lastActiveSceneView ?? (SceneView.sceneViews.Count > 0 ? (SceneView)SceneView.sceneViews[0] : null);
                if (sceneView != null)
                {
                    cam = sceneView.camera;
                }
            }

            if (cam == null)
            {
                cam = Camera.main;
            }

            if (cam == null)
            {
                cam = UnityEngine.Object.FindObjectOfType<Camera>();
            }

            if (cam == null)
            {
                throw new InvalidOperationException("No camera available to capture screenshot.");
            }

            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            Texture2D tex = null;
            byte[] pngBytes = null;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;

                tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();

                pngBytes = tex.EncodeToPNG();
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                if (tex != null)
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                }
            }

            var outDir = ScreenshotDirectory;
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmssfff");
            var filePath = Path.Combine(outDir, $"screenshot_{timestamp}.png");
            File.WriteAllBytes(filePath, pngBytes);

            // Auto cleanup old screenshots according to BridgeSettings.MaxScreenshots
            CleanupOldScreenshots(BridgeSettings.MaxScreenshots);

            return new
            {
                filePath = filePath.Replace('\\', '/'),
                width = width,
                height = height,
                cameraName = cam.name,
                base64 = includeBase64 ? Convert.ToBase64String(pngBytes) : null
            };
        }

        public static string ScreenshotDirectory
        {
            get
            {
                var dir = Path.Combine(Directory.GetCurrentDirectory(), "Library", "UnityMcp", "Screenshots");
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                return dir;
            }
        }

        public static void CleanupOldScreenshots(int maxCount)
        {
            if (maxCount <= 0) return;

            try
            {
                var dir = ScreenshotDirectory;
                var dirInfo = new DirectoryInfo(dir);
                var files = dirInfo.GetFiles("screenshot_*.png");
                if (files.Length > maxCount)
                {
                    Array.Sort(files, (a, b) => a.CreationTimeUtc.CompareTo(b.CreationTimeUtc));
                    var deleteCount = files.Length - maxCount;
                    for (int i = 0; i < deleteCount; i++)
                    {
                        try
                        {
                            files[i].Delete();
                        }
                        catch
                        {
                            // Ignore individual file deletion issues
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                BridgeLogger.Warning("Failed to cleanup old screenshots: " + ex.Message);
            }
        }

        public static int ClearScreenshots()
        {
            try
            {
                var dir = ScreenshotDirectory;
                var dirInfo = new DirectoryInfo(dir);
                var files = dirInfo.GetFiles("screenshot_*.png");
                int count = 0;
                foreach (var file in files)
                {
                    try
                    {
                        file.Delete();
                        count++;
                    }
                    catch
                    {
                        // Ignore
                    }
                }
                return count;
            }
            catch (Exception ex)
            {
                BridgeLogger.Warning("Failed to clear screenshots: " + ex.Message);
                return 0;
            }
        }
    }
}