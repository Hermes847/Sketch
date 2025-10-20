#ifndef SHADER_UTILS_INCLUDED
#define SHADER_UTILS_INCLUDED

inline float3 ProjectOnPlane( float3 vec, float3 normal )
{
    return vec - normal * dot( vec, normal );
}
float2 GetCylinderUV_SS (float3 tangent,float l,float3 world_position,float3 center,float radius)
{
    const float3 t = normalize(tangent);
    const float3 view = ProjectOnPlane(world_position - _WorldSpaceCameraPos,t);
    const float3 view_dir = normalize(view); 
    const float3 c = world_position - view;
    const float3 oc = center - c;
    const float3 oc_dir = normalize(oc);
    const float3 d = length(oc);
    const float tan_alpha = radius/sqrt(d*d - radius*radius);
    const float3 cross_view_oc = cross(view_dir,oc_dir);
    const float tan_theta = length(cross_view_oc)/dot(view_dir,oc_dir);
    const float s = -sign(dot(cross_view_oc,t));
    float u = s * tan_theta/tan_alpha * 0.5 + 0.5;
    float2 uv = float2(u,l);
    return uv;
}
#endif
