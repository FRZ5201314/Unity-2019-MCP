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

            Texture2D texture = null;
            var captureMode = "CameraRender";
            var includesOverlayUI = false;
            var cameraName = (string)null;

            if (string.Equals(target, "GameView", StringComparison.OrdinalIgnoreCase))
            {
                // 优先使用 ScreenCapture，Play Mode 下可以包含 Screen Space Overlay UI。
                texture = TryCaptureGameView(width, height);
                if (texture != null)
                {
                    captureMode = "ScreenCapture";
                    includesOverlayUI = true;
                }
            }

            if (texture == null)
            {
                var camera = ResolveCamera(target);
                if (camera == null)
                {
                    throw new InvalidOperationException("No camera available to capture screenshot.");
                }

                cameraName = camera.name;
                texture = RenderCamera(camera, width, height);
                captureMode = string.Equals(target, "SceneView", StringComparison.OrdinalIgnoreCase) ? "SceneViewCamera" : "CameraRender";
                includesOverlayUI = false;
            }

            byte[] pngBytes;
            try
            {
                pngBytes = texture.EncodeToPNG();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            var outDir = ScreenshotDirectory;
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmssfff");
            var filePath = Path.Combine(outDir, $"screenshot_{timestamp}.png");
            File.WriteAllBytes(filePath, pngBytes);

            // 按配置自动清理旧截图。
            CleanupOldScreenshots(BridgeSettings.MaxScreenshots);

            return new
            {
                filePath = filePath.Replace('\\', '/'),
                width = width,
                height = height,
                cameraName = cameraName,
                captureMode = captureMode,
                includesOverlayUI = includesOverlayUI,
                includesGizmos = false,
                mimeType = "image/png",
                base64 = includeBase64 ? Convert.ToBase64String(pngBytes) : null
            };
        }

        public static string ScreenshotDirectoryPath
        {
            get
            {
                return Path.Combine(AssetPathUtil.GetProjectRoot(), "Library", "UnityMcp", "Screenshots");
            }
        }

        public static string ScreenshotDirectory
        {
            get
            {
                var dir = ScreenshotDirectoryPath;
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                return dir;
            }
        }

        public static void CleanupOldScreenshots(int maxCount)
        {
            if (maxCount <= 0)
            {
                return;
            }

            try
            {
                var dir = ScreenshotDirectory;
                var dirInfo = new DirectoryInfo(dir);
                var files = dirInfo.GetFiles("screenshot_*.png");
                if (files.Length > maxCount)
                {
                    Array.Sort(files, (a, b) => a.CreationTimeUtc.CompareTo(b.CreationTimeUtc));
                    var deleteCount = files.Length - maxCount;
                    for (var i = 0; i < deleteCount; i++)
                    {
                        try
                        {
                            files[i].Delete();
                        }
                        catch
                        {
                            // Ignore individual file deletion issues.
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
                var dirInfo = new DirectoryInfo(ScreenshotDirectory);
                var files = dirInfo.GetFiles("screenshot_*.png");
                var count = 0;
                foreach (var file in files)
                {
                    try
                    {
                        file.Delete();
                        count++;
                    }
                    catch
                    {
                        // Ignore.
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

        private static Camera ResolveCamera(string target)
        {
            if (string.Equals(target, "SceneView", StringComparison.OrdinalIgnoreCase))
            {
                var sceneView = SceneView.lastActiveSceneView ?? (SceneView.sceneViews.Count > 0 ? (SceneView)SceneView.sceneViews[0] : null);
                if (sceneView != null && sceneView.camera != null)
                {
                    return sceneView.camera;
                }
            }

            var camera = Camera.main;
            if (camera != null)
            {
                return camera;
            }

            return UnityEngine.Object.FindObjectOfType<Camera>();
        }

        private static Texture2D TryCaptureGameView(int width, int height)
        {
            Texture2D captured = null;
            try
            {
                // 编辑器未进入 Play Mode 时该调用可能不可用，失败后回退到相机渲染。
                captured = ScreenCapture.CaptureScreenshotAsTexture();
                if (captured == null || captured.width <= 1 || captured.height <= 1)
                {
                    if (captured != null)
                    {
                        UnityEngine.Object.DestroyImmediate(captured);
                    }
                    return null;
                }

                var result = ScaleTexture(captured, width, height);
                UnityEngine.Object.DestroyImmediate(captured);
                return result;
            }
            catch
            {
                if (captured != null)
                {
                    UnityEngine.Object.DestroyImmediate(captured);
                }
                return null;
            }
        }

        private static Texture2D ScaleTexture(Texture source, int width, int height)
        {
            var renderTexture = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = renderTexture;
                Graphics.Blit(source, renderTexture);
                var result = new Texture2D(width, height, TextureFormat.RGB24, false);
                result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                result.Apply();
                return result;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(renderTexture);
            }
        }

        private static Texture2D RenderCamera(Camera camera, int width, int height)
        {
            var renderTexture = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            Texture2D texture = null;
            try
            {
                camera.targetTexture = renderTexture;
                camera.Render();
                RenderTexture.active = renderTexture;

                texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                return texture;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(renderTexture);
            }
        }
    }
}
