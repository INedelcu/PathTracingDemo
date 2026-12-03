using UnityEngine;
using UnityEngine.Rendering;

[CreateAssetMenu(menuName = "Rendering/BasicRenderPipelineAsset")]
public class BasicRenderPipelineAsset : RenderPipelineAsset<BasicRenderPipelineInstance>
{
    protected override RenderPipeline CreatePipeline() => new BasicRenderPipelineInstance(this);
}
