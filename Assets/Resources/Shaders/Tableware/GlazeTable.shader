Shader "After Firing/Glaze Table"
{
    Properties
    {
        _MainTex ("Piece", 2D) = "white" {}
        _Glints ("Light", 2D) = "black" {}
        _Ground ("Underglaze", 2D) = "white" {}
        _Leaf ("Leaves", 2D) = "white" {}
        _Decals ("Transfers", 2D) = "white" {}
        _Join ("Join", 2D) = "white" {}
        _Inset ("Inset", 2D) = "black" {}
        _Field ("Brush field", 2D) = "black" {}
        _Resist ("Petals", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off
        ZTest Always
        ZWrite Off

        CGINCLUDE
        #include "GlazeLayers.cginc"
        #include "Handwork.cginc"
        ENDCG

        Pass
        {
            Name "Coat"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Coat
            ENDCG
        }
        Pass
        {
            Name "Leaves"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Leaves
            ENDCG
        }
        Pass
        {
            Name "Feather"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Feather
            ENDCG
        }
        Pass
        {
            Name "Stamp"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Stamp
            ENDCG
        }
        Pass
        {
            Name "Stack"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Stack
            ENDCG
        }
        Pass
        {
            Name "DotWork"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment DotWork
            ENDCG
        }
        Pass
        {
            Name "Immerse"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Immerse
            ENDCG
        }
        Pass
        {
            Name "Honey"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Honey
            ENDCG
        }
        Pass
        {
            Name "Sgraffito"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Sgraffito
            ENDCG
        }
        Pass
        {
            Name "Repair"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Repair
            ENDCG
        }
        Pass
        {
            Name "Overlap"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Overlap
            ENDCG
        }
        Pass
        {
            Name "ThrowClay"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment ThrowClay
            ENDCG
        }
        Pass
        {
            Name "Pairs"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Pairs
            ENDCG
        }
        Pass
        {
            Name "Medallion"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Medallion
            ENDCG
        }
    }
}
