using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Adverty5.Editor
{
    public static class AdvertyProjectGraphicsResolver
    {
        [InitializeOnLoadMethod]
        private static void InitOnLoad()
        {
            EditorApplication.update += AdaptAdvertyFilesToRenderPipeline;

            foreach (RenderPipelineAsset asset in GraphicsSettings.allConfiguredRenderPipelines)
            {
                if (asset != null && RenderFeatureResolver.HasNullRenderFeature(asset))
                {
                    RenderFeatureResolver.RemoveOutdatedFeature();
                }
            }
        }

        public static void AdaptAdvertyFilesToRenderPipeline()
        {
            if (EditorApplication.isCompiling || Application.isPlaying)
            {
                return;
            }

            if (string.IsNullOrEmpty(SDKLocator.AdvertyDirectory))
            {
                Debug.LogError("Adverty SDK Locator failed to locate SDK");
                return;
            }

            MaterialConverter.Convert(GraphicsSettings.currentRenderPipeline != null);
        }

        private static class MaterialConverter
        {
            private static string URP_SHADER_NAME = "Universal Render Pipeline/Lit";
            private static string BUILD_IN_SHADER_NAME = "Standard";

            public static void Convert(bool toURP)
            {
                List<Material> materials = AssetDatabase
                                               .FindAssets("t:Material", new string[] { SDKLocator.AdvertyAssetPath,
                                                                                        SDKLocator.SamplesAssetPath })
                                               .ToList()
                                               .ConvertAll(guid =>
                                                           {
                                                               string path = AssetDatabase.GUIDToAssetPath(guid);
                                                               return AssetDatabase.LoadAssetAtPath<Material>(path);
                                                           });

                materials.RemoveAll(material =>
                                    { return material == null || ShouldIgnoreMaterial(material); });

                Shader defaultURPShader = Shader.Find(URP_SHADER_NAME);
                Shader defaultBuildInShader = Shader.Find(BUILD_IN_SHADER_NAME);
                bool isDirty = false;
                materials.Where(material => material.shader.name == (toURP ? BUILD_IN_SHADER_NAME : URP_SHADER_NAME))
                    .ToList()
                    .ForEach(material =>
                             {
                                 if (toURP)
                                 {
                                     Texture texture = material.mainTexture;
                                     material.shader = defaultURPShader;
                                     material.SetTexture("_BaseMap", texture);
                                     Debug.Log("Patch material: " + material.name + " to " + defaultURPShader.name);
                                     isDirty = true;
                                 }
                                 else
                                 {
                                     Texture texture = material.GetTexture("_BaseMap");
                                     material.shader = defaultBuildInShader;
                                     material.mainTexture = texture;
                                     Debug.Log("Patch material: " + material.name + " to " + defaultBuildInShader.name);
                                     isDirty = true;
                                 }
                             });
                if (isDirty)
                {
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }
            }

            private static bool ShouldIgnoreMaterial(Material material)
            {
                return material.shader.name != URP_SHADER_NAME && material.shader.name != BUILD_IN_SHADER_NAME;
            }
        }

        private static class RenderFeatureResolver
        {
            private static Assembly universalRenderPipelineAssembly;
            private static Assembly advertyUrpSupportAssembly;
            private static UnityEngine.Object defaultRenderer;
            private static int NullRenderFeatureIndex = -1;
            private static SerializedObject renderSerialized;
            private static SerializedProperty renderFeaturesProperty;
            private static SerializedProperty renderFeatureMapProperty;

            public static bool HasNullRenderFeature(RenderPipelineAsset asset)
            {
                try
                {
                    advertyUrpSupportAssembly = Assembly.Load("Adverty5.URPSupport");
                    universalRenderPipelineAssembly = Assembly.Load("Unity.RenderPipelines.Universal.Runtime");
                    if (advertyUrpSupportAssembly == null || universalRenderPipelineAssembly == null)
                    {
                        return false;
                    }

                    defaultRenderer = GetDefaultRenderer(asset) as UnityEngine.Object;

                    if (defaultRenderer == null)
                    {
                        return false;
                    }

                    renderSerialized = new SerializedObject(defaultRenderer);
                    renderFeaturesProperty = renderSerialized.FindProperty("m_RendererFeatures");
                    renderFeatureMapProperty = renderSerialized.FindProperty("m_RendererFeatureMap");
                    if (renderFeatureMapProperty == null || renderFeaturesProperty == null)
                    {
                        return false;
                    }

                    renderSerialized.Update();
                    for (int i = 0; i < renderFeaturesProperty.arraySize; i++)
                    {
                        SerializedProperty componentProp = renderFeaturesProperty.GetArrayElementAtIndex(i);
                        if (componentProp != null && componentProp.objectReferenceValue == null)
                        {
                            NullRenderFeatureIndex = i;
                            return true;
                        }
                    }
                }
                catch
                {
                    return false;
                }

                return false;
            }

            public static void RemoveOutdatedFeature()
            {
                renderSerialized.Update();
                renderFeaturesProperty.DeleteArrayElementAtIndex(NullRenderFeatureIndex);
                renderFeatureMapProperty.DeleteArrayElementAtIndex(NullRenderFeatureIndex);

                renderSerialized.ApplyModifiedProperties();

                if (EditorUtility.IsPersistent(defaultRenderer))
                {
                    AssetDatabase.SaveAssetIfDirty(defaultRenderer);
                }
            }

            private static object GetDefaultRenderer(RenderPipelineAsset asset)
            {
                Type universalRenderPipelineAssetType = universalRenderPipelineAssembly.GetType(
                    "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
                if (universalRenderPipelineAssetType == null)
                {
                    return null;
                }

                Type scriptableRenderDataType =
                    universalRenderPipelineAssembly.GetType("UnityEngine.Rendering.Universal.ScriptableRendererData");
                if (scriptableRenderDataType == null)
                {
                    return null;
                }

                FieldInfo rendererDataListField = universalRenderPipelineAssetType.GetField(
                    "m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance);
                if (rendererDataListField == null)
                {
                    return null;
                }

                object rendererDataList = rendererDataListField.GetValue(asset);
                if (rendererDataList == null)
                {
                    return null;
                }

                Type renderDataListType = rendererDataList.GetType();
                if (renderDataListType != null && renderDataListType.IsArray)
                {
                    Type elementType = renderDataListType.GetElementType();
                    if (elementType != null && elementType == scriptableRenderDataType)
                    {
                        int defaultRendererIndex = GetDefaultRendererIndex(universalRenderPipelineAssetType, asset);
                        if (defaultRendererIndex == -1)
                        {
                            return null;
                        }
                        return ((Array)rendererDataList).GetValue(defaultRendererIndex);
                    }
                }

                return null;
            }

            private static int GetDefaultRendererIndex(Type assetType, object asset)
            {
                FieldInfo fieldInfo =
                    assetType.GetField("m_DefaultRendererIndex", BindingFlags.NonPublic | BindingFlags.Instance);
                if (fieldInfo == null)
                {
                    return -1;
                }
                return (int)fieldInfo.GetValue(asset);
            }
        }
    }
}
