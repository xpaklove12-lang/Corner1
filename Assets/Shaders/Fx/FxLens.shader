// 렌즈와 색 보정 효과를 한 셰이더로 그린다. _FxLensMode로 비네트, 흑백, 색수차, 레터박스, 색 물들이기, 글리치, 눈 깜빡임, 충격파, 집중선, 물결, 반전, 세피아, 원형 닫힘, 조명, 임팩트 프레임, 휙 돌리기, 밝기·대비, 아지랑이, 색 단계 줄이기, 색 온도, 빛 새기, 소용돌이, 두 색 입히기를 고른다. 빈 번호는 쓰지 않는다.
Shader "Hidden/EyeMaze/Fx/Lens"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "Lens"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "FxMaskCommon.hlsl"

            float _FxLensMode;
            float _FxAmount;
            float4 _FxColor;
            float4 _FxColor2;
            float4 _FxCenter;
            // x: 크기, y: 부드러움, z: 화면 가로세로 비율, w: 모양(비네트는 둥근 정도)
            float4 _FxParams;

            half3 SampleColor(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
            }

            // 옮긴 자리에서 색을 읽되, 그 자리가 가림판 밖이면 원래 색을 쓴다. 요소에만 걸 때 바깥 그림이 요소 안으로 들어오지 않는다.
            half3 SampleInside(float2 uv, half3 original)
            {
                return lerp(original, SampleColor(uv), FxMaskAt(uv));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                half3 result = color.rgb;
                float mask = FxMaskAt(uv);
                float amount = saturate(_FxAmount);

                if (_FxLensMode < 0.5)
                {
                    // 비네트: 중심에서 멀수록 색으로 덮는다. 둥근 정도가 1이면 화면 비율과 상관없이 원이다.
                    float2 d = uv - _FxCenter.xy;
                    d.x *= lerp(1.0, _FxParams.z, _FxParams.w);
                    float edge = smoothstep(_FxParams.x, _FxParams.x + max(_FxParams.y, 0.001), length(d));
                    result = lerp(color.rgb, _FxColor.rgb, edge * amount);
                }
                else if (_FxLensMode < 1.5)
                {
                    // 흑백: 밝기만 남기고 물들일 색을 곱한다. 흰색이면 회색조, 갈색이면 세피아다.
                    half luma = dot(color.rgb, half3(0.2126, 0.7152, 0.0722));
                    result = lerp(color.rgb, luma * _FxColor.rgb, amount);
                }
                else if (_FxLensMode < 2.5)
                {
                    // 색수차: 중심에서 바깥으로 빨강과 파랑을 반대로 밀어 가장자리일수록 많이 갈라진다.
                    float2 d = uv - _FxCenter.xy;
                    float2 offset = d * _FxParams.x * amount;
                    // 요소에만 걸 때는 가림판 밖에서 끌어온 색을 쓰지 않아, 요소 안에 바깥 그림의 색이 번지지 않는다.
                    float2 uvR = uv + offset;
                    float2 uvB = uv - offset;
                    half r = lerp(color.r, SampleColor(uvR).r, FxMaskAt(uvR));
                    half b = lerp(color.b, SampleColor(uvB).b, FxMaskAt(uvB));
                    result = half3(r, color.g, b);
                }
                else if (_FxLensMode < 3.5)
                {
                    // 레터박스: 위아래에서 띠가 들어온다. 크기는 다 들어왔을 때 띠 하나의 화면 높이 비율이다.
                    float bar = _FxParams.x * amount;
                    float inBar = step(uv.y, bar) + step(1.0 - bar, uv.y);
                    result = lerp(color.rgb, _FxColor.rgb, saturate(inBar));
                }
                else if (_FxLensMode < 4.5)
                {
                    // 색 물들이기: 화면에 색을 곱하고, 어두운 곳일수록 그 색을 조금 더해 그림자까지 그 색 기운이 돈다.
                    half luma = dot(color.rgb, half3(0.2126, 0.7152, 0.0722));
                    half3 tinted = color.rgb * _FxColor.rgb + _FxColor.rgb * _FxParams.x * (1.0 - saturate(luma));
                    result = lerp(color.rgb, tinted, amount);
                }
                else if (_FxLensMode < 7.5)
                {
                    // 글리치: 가로 띠마다 씨앗으로 정한 일부 띠를 옆으로 밀고, 빨강과 파랑을 어긋나게 한다.
                    float slice = floor(uv.y * _FxParams.z);
                    // 띠 번호와 씨앗을 따로 섞어, 프레임마다 튀는 띠가 이웃으로 밀리지 않고 새로 정해진다.
                    float noise = frac(sin(slice * 78.233 + _FxParams.y * 12.9898) * 43758.5453);
                    float moved = step(1.0 - 0.4 * amount, noise);
                    float2 g = float2(uv.x + (noise - 0.5) * 2.0 * _FxParams.x * amount * moved, uv.y);
                    float split = _FxParams.w * amount;
                    float2 gR = g + float2(split, 0.0);
                    float2 gB = g - float2(split, 0.0);
                    result = half3(SampleInside(gR, color.rgb).r, SampleInside(g, color.rgb).g, SampleInside(gB, color.rgb).b);
                }
                else if (_FxLensMode < 8.5)
                {
                    // 눈 깜빡임: 위아래 눈꺼풀이 둥근 가장자리로 내려오고 올라와, 다 감기면 가운데에서 만난다.
                    float dx = (uv.x - 0.5) * 2.0;
                    float lid = 0.5 * amount - _FxParams.y * amount * (1.0 - amount) * dx * dx;
                    // 막 감기기 시작할 때는 가장자리 폭도 얇게 해, 처음과 끝에 띠가 튀지 않게 한다.
                    float soft = max(_FxParams.z * saturate(amount * 4.0), 0.0005);
                    float top = smoothstep(1.0 - lid - soft, 1.0 - lid, uv.y);
                    float bottom = 1.0 - smoothstep(lid, lid + soft, uv.y);
                    result = lerp(color.rgb, _FxColor.rgb, saturate(top + bottom) * step(0.001, amount));
                }
                else if (_FxLensMode < 9.5)
                {
                    // 충격파: 중심에서 반지름 x로 퍼지는 고리 자리의 화면을 바깥으로 밀어 일렁이게 한다.
                    float2 d = uv - _FxCenter.xy;
                    d.x *= _FxParams.w;
                    float dist = length(d);
                    float ring = saturate(1.0 - abs(dist - _FxParams.x) / max(_FxParams.y, 0.001));
                    ring = ring * ring * (3.0 - 2.0 * ring);
                    float2 dir = dist > 0.0001 ? d / dist : float2(0.0, 0.0);
                    dir.x /= _FxParams.w;
                    result = SampleInside(uv - dir * ring * _FxParams.z * amount, color.rgb);
                }
                else if (_FxLensMode < 10.5)
                {
                    // 집중선: 중심을 도는 각도를 x개 칸으로 나눠 칸마다 씨앗으로 선을 켜고, 안쪽 반지름 z 밖에서만 보인다.
                    float2 d = uv - _FxCenter.xy;
                    d.x *= _FxParams.w;
                    float angle = atan2(d.y, d.x) / 6.2831853 + 0.5;
                    float spoke = floor(angle * _FxParams.x);
                    float noise = frac(sin(spoke * 12.9898 + _FxParams.y * 4.1414) * 43758.5453);
                    float lineOn = step(1.0 - 0.45 * amount, noise);
                    // 칸마다 가운데 4분의 1 폭만 칠해 얇은 선으로 보이게 하고, 걷힐 때는 선 수와 함께 진하기도 준다.
                    float local = frac(angle * _FxParams.x);
                    float thin = 1.0 - smoothstep(0.08, 0.13, abs(local - 0.5));
                    float reach = smoothstep(_FxParams.z, _FxParams.z + 0.25, length(d));
                    result = lerp(color.rgb, _FxColor.rgb, lineOn * thin * reach * _FxColor.a * saturate(amount * 1.5));
                }
                else if (_FxLensMode < 11.5)
                {
                    // 물결: 가로줄마다 사인 곡선으로 옆으로 밀어 화면이 물속처럼 일렁인다. x 폭, z 줄 수, y 흐르는 위상.
                    float2 w = float2(uv.x + sin(uv.y * _FxParams.z * 6.2831853 + _FxParams.y) * _FxParams.x * amount, uv.y);
                    result = SampleInside(w, color.rgb);
                }
                else if (_FxLensMode < 12.5)
                {
                    // 반전: 색을 뒤집는다. 세기만큼 원래 색과 섞는다.
                    result = lerp(color.rgb, 1.0 - color.rgb, amount);
                }
                else if (_FxLensMode < 13.5)
                {
                    // 세피아: 옛 사진 색으로 바꾼 뒤 x만큼 종이 색으로 바래게 한다.
                    half3 sepia = half3(dot(color.rgb, half3(0.393, 0.769, 0.189)), dot(color.rgb, half3(0.349, 0.686, 0.168)), dot(color.rgb, half3(0.272, 0.534, 0.131)));
                    sepia = lerp(saturate(sepia), _FxColor.rgb, _FxParams.x);
                    result = lerp(color.rgb, sepia, amount);
                }
                else if (_FxLensMode < 14.5)
                {
                    // 원형 닫힘: 중심에서 x 반지름 밖을 색으로 덮는다. y 가장자리 폭, z 화면 비율.
                    float2 d = uv - _FxCenter.xy;
                    d.x *= _FxParams.z;
                    float cover = smoothstep(_FxParams.x, _FxParams.x + _FxParams.y, length(d));
                    result = lerp(color.rgb, _FxColor.rgb, cover);
                }
                else if (_FxLensMode < 16.5)
                {
                    // 조명: 중심에서 x 반지름 안만 밝게 두고 밖을 색으로 어둡게 한다. y 가장자리 폭, z 화면 비율.
                    float2 d = uv - _FxCenter.xy;
                    d.x *= _FxParams.z;
                    float outside = smoothstep(_FxParams.x, _FxParams.x + _FxParams.y, length(d));
                    result = lerp(color.rgb, _FxColor.rgb, outside * _FxColor.a * amount);
                }
                else if (_FxLensMode < 18.5)
                {
                    // 임팩트 프레임: 밝기 x를 문턱으로 화면을 두 색으로 나눈다. y가 1이면 어두운 곳을 밝은 색으로 뒤집는다.
                    half luma = dot(color.rgb, half3(0.2126, 0.7152, 0.0722));
                    float bright = step(_FxParams.x, luma);
                    bright = lerp(bright, 1.0 - bright, _FxParams.y);
                    half3 frame = lerp(_FxColor.rgb, half3(1.0, 1.0, 1.0), bright);
                    result = lerp(color.rgb, frame, amount);
                }
                else if (_FxLensMode < 19.5)
                {
                    // 휙 돌리기: 화면을 x만큼 옆으로 밀면서 같은 방향으로 y 길이만큼 길게 끌린 자국을 남긴다. z는 방향(1 오른쪽, -1 왼쪽).
                    float2 dir = float2(_FxParams.z, 0.0);
                    float2 start = uv + dir * _FxParams.x * amount;
                    half3 smear = 0;
                    [unroll]
                    for (int k = 0; k < 12; k++)
                    {
                        smear += SampleInside(start + dir * _FxParams.y * amount * (k / 11.0 - 0.5), color.rgb);
                    }
                    result = smear / 12.0;
                }
                else if (_FxLensMode < 20.5)
                {
                    // 밝기·대비: 가운데 회색을 기준으로 대비 x배로 벌리고 밝기 y를 더한다.
                    half3 graded = (color.rgb - 0.5) * _FxParams.x + 0.5 + _FxParams.y;
                    result = lerp(color.rgb, max(graded, 0.0), amount);
                }
                else if (_FxLensMode < 21.5)
                {
                    // 아지랑이: 두 겹 사인 물결을 위로 흘려 화면이 뜨거운 공기처럼 잘게 일렁인다. x 폭, y 흐르는 위상, z 촘촘함.
                    // 위상을 빼야 물결 마루가 화면 위쪽으로 올라간다.
                    float wobble = sin(uv.y * _FxParams.z - _FxParams.y) * 0.6 + sin(uv.y * _FxParams.z * 2.3 + uv.x * 9.0 - _FxParams.y * 1.7) * 0.4;
                    float2 h = uv + float2(wobble, wobble * 0.3) * _FxParams.x * amount;
                    result = SampleInside(h, color.rgb);
                }
                else if (_FxLensMode < 22.5)
                {
                    // 색 단계 줄이기: 채널마다 검정과 흰색을 넣어 x단계로 끊어 포스터처럼 만든다.
                    float gaps = max(_FxParams.x - 1.0, 1.0);
                    half3 stepped = floor(saturate(color.rgb) * gaps + 0.5) / gaps;
                    result = lerp(color.rgb, stepped, amount);
                }
                else if (_FxLensMode < 24.5)
                {
                    // 색 온도: 따뜻하면 빨강을 올리고 파랑을 내리며, 차가우면 반대로 한다. x가 -1(차가움)에서 1(따뜻함).
                    half3 balance = half3(1.0 + 0.25 * _FxParams.x, 1.0 + 0.05 * _FxParams.x, 1.0 - 0.25 * _FxParams.x);
                    result = lerp(color.rgb, color.rgb * balance, amount);
                }
                else if (_FxLensMode < 27.5)
                {
                    // 빛 새기: 중심 쪽 화면 가장자리에서 따뜻한 빛이 번져 들어와 화면에 더해진다. x 번지는 반지름, y 천천히 일렁이는 위상, z 화면 비율.
                    float2 d = uv - _FxCenter.xy;
                    d.x *= _FxParams.z;
                    float breathe = 0.85 + 0.15 * sin(_FxParams.y);
                    float leak = saturate(1.0 - length(d) / max(_FxParams.x * breathe, 0.001));
                    leak *= leak;
                    result = color.rgb + _FxColor.rgb * leak * _FxColor.a * amount;
                }
                else if (_FxLensMode < 29.5)
                {
                    // 소용돌이: 중심에서 x 반지름 안을 가까울수록 많이 y 라디안까지 돌려 읽는다. z 화면 비율.
                    float2 d = uv - _FxCenter.xy;
                    d.x *= _FxParams.z;
                    float dist = length(d);
                    float fall = saturate(1.0 - dist / max(_FxParams.x, 0.001));
                    float angle = _FxParams.y * amount * fall * fall;
                    float cosA = cos(angle);
                    float sinA = sin(angle);
                    float2 r = float2(d.x * cosA - d.y * sinA, d.x * sinA + d.y * cosA);
                    r.x /= _FxParams.z;
                    result = SampleInside(_FxCenter.xy + r, color.rgb);
                }
                else
                {
                    // 두 색 입히기: 어두운 곳은 그림자 색(_FxColor2), 밝은 곳은 밝은 색(_FxColor)으로 칠한다. 두 색은 같은 방식으로 넣어 색 공간이 같다.
                    half luma = dot(color.rgb, half3(0.2126, 0.7152, 0.0722));
                    half3 duo = lerp(_FxColor2.rgb, _FxColor.rgb, saturate(luma));
                    result = lerp(color.rgb, duo, amount);
                }

                color.rgb = lerp(color.rgb, result, mask);
                return color;
            }
            ENDHLSL
        }
    }
}
