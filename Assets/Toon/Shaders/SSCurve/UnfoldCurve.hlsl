 inline float4 moveOnScreen(float4 cs, float2 screenOffset)
 {
     float2 sp = _ScreenParams.xy * (cs.xy / cs.w * 0.5 + 0.5);
     return float4(((sp - _ProjectionParams.x * screenOffset) / _ScreenParams.xy - 0.5) * 2 * cs.w,cs.z,cs.w);
 }

inline float2 cs2ss(float4 cs)
 { 
     return _ScreenParams.xy * (cs.xy / cs.w * 0.5 + 0.5);
 }
void UnfoldCurve_float(float3 objPosition,float4 tangent,float curveWidth,out float2 uv,out float3 position)
{
    float4 pos_cs = mul(UNITY_MATRIX_VP,float4(objPosition,1));
    float4 tan_cs = mul(UNITY_MATRIX_VP,float4(objPosition + tangent.xyz,1));
    float dir = sign(tangent.w);
    float dist = abs(tangent.w);
    uv = float2(dist,dir*0.5+0.5);
    float2 tan_ss = cs2ss(tan_cs);
    float2 pos_ss = cs2ss(pos_cs);
    float2 dir_ss = normalize(tan_ss - pos_ss); 
    
    float2 offsetDir = dir * float2(dir_ss.y,-dir_ss.x);
    float3 dir_obj = normalize(mul(UNITY_MATRIX_I_VP,float4(offsetDir,0,0)).xyz);
    position = objPosition + dir_obj*curveWidth;
}