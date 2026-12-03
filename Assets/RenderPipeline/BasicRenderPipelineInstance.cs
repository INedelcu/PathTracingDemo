using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;

public class BasicRenderPipelineInstance : RenderPipeline
{
    private BasicRenderPipelineAsset renderPipelineAsset;

    public BasicRenderPipelineInstance(BasicRenderPipelineAsset asset)
    {
        renderPipelineAsset = asset;
    }

    protected override void Dispose(bool disposing)
    {
    }

    protected override void Render (ScriptableRenderContext context, List<Camera> cameras)
    {
        bool error = false;

        error = error || !SystemInfo.supportsRayTracing;

        if (error)
        {
            CommandBuffer commandBuffer = new CommandBuffer();

            if (!SystemInfo.supportsRayTracing)
                Debug.Log("The RayTracing API is not supported by this GPU or by the current graphics API.");

            commandBuffer.ClearRenderTarget(true, true, Color.magenta);
            context.ExecuteCommandBuffer(commandBuffer);
            context.Submit();
            commandBuffer.Release();
            return;
        }

#if UNITY_6000_4_OR_NEWER
        UnityEngine.Object[] lights = UnityEngine.Object.FindObjectsByType<Light>();
#else
        UnityEngine.Object[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
#endif

        bool lightSet = false;

        foreach (UnityEngine.Object o in lights)
        {
            Light light = (Light)o;
            if (light != null)
            {
                if (light.type == LightType.Directional)
                {
                    Shader.SetGlobalVector("BasicSRPWorldSpaceLightDir", -light.transform.forward);
                    lightSet = true;
                    break;
                }
            }
        }

        if (!lightSet)
        {
            Shader.SetGlobalVector("BasicSRPWorldSpaceLightDir", -Vector3.down);
        }

        try
        {
            foreach (Camera camera in cameras)
            {
                CommandBuffer commandBuffer = new CommandBuffer();

                context.SetupCameraProperties(camera);

                if (camera.cameraType == CameraType.Game)
                    BeginCameraRendering(context, camera);

                if (camera.TryGetCullingParameters(out var cullingParameters))
                {
                    var cullingResults = context.Cull(ref cullingParameters);

                    bool clearDepth = camera.clearFlags != CameraClearFlags.Nothing;
                    bool clearColor = camera.clearFlags == CameraClearFlags.SolidColor;
                    commandBuffer.ClearRenderTarget(clearDepth, clearColor, camera.backgroundColor.linear);

                    var shaderTagIds = new ShaderTagId[]
                    {
                        new ShaderTagId("SRPDefaultUnlit"),
                        new ShaderTagId("ForwardBase"),
                    };

                    var opaqueDesc = new RendererListDesc(shaderTagIds, cullingResults, camera)
                    {
                        sortingCriteria = SortingCriteria.CommonOpaque,
                        renderQueueRange = RenderQueueRange.opaque,
                    };
                    commandBuffer.DrawRendererList(context.CreateRendererList(opaqueDesc));

                    if (camera.clearFlags == CameraClearFlags.Skybox && RenderSettings.skybox != null)
                    {
                        commandBuffer.DrawRendererList(context.CreateSkyboxRendererList(camera));
                    }

                    var transparentDesc = new RendererListDesc(shaderTagIds, cullingResults, camera)
                    {
                        sortingCriteria = SortingCriteria.CommonTransparent,
                        renderQueueRange = RenderQueueRange.transparent,
                    };
                    commandBuffer.DrawRendererList(context.CreateRendererList(transparentDesc));
                }

                context.ExecuteCommandBuffer(commandBuffer);

                commandBuffer.Release();

                context.Submit();

                if (camera.cameraType == CameraType.Game)
                    EndCameraRendering(context, camera);
            }
        }
        catch (Exception )
        {
        }

        EndContextRendering(context, cameras);
    }
}
