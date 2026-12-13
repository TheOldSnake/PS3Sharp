namespace PS3Sharp.Cell.Rsx
{
    internal static class RsxConstants
    {
        internal enum GcmLocation : int
        {
            GcmLocationRsx = 0,     // Memory buffer is located in RSX memory.
            GcmLocationCell = 1,    // Memory buffer is located in main memory.
            GcmLocationReport = 2,  // Memory buffer is located in report memory.
        }

        internal enum GcmFlipStatus : ulong
        {
            Done = 0,
            Waiting = 1,
        }

        internal enum GcmVertexFormat : int
        {
            Undefined = 0,
            NormalizedSigned16 = 1,
            Float32 = 2,
            Float16 = 3,
            NormalizedUnsigned8 = 4,
            Signed16 = 5,
            Compressed32 = 6,
            Unsigned8 = 7
        }

        internal enum GcmTextureFormat : int
        {
            L8 = 0x00000100,
            A1r5g5b5 = 0x00000200,
            A4r4g4b4 = 0x00000300,
            R5g6b5 = 0x00000400,
            A8r8g8b8 = 0x00000500,
            Dxt1 = 0x00000600,
            Dxt3 = 0x00000700,
            Dxt5 = 0x00000800,
            G8b8 = 0x00000B00,
            A8l8 = 0x00001800,
        }

        internal enum GcmIndexArrayType : int
        {
            IndexArrayI32 = 0,
            IndexArrayI16 = 1
        }

        internal enum GcmPrimitive : int
        {
            Points = 1,
            Lines = 2,
            LineLoop = 3,
            LineStrip = 4,
            Triangles = 5,
            TriangleStrip = 6,
            TriangleFan = 7,
            Quads = 8,
            QuadStrip = 9,
            Polygon = 10
        }

        internal enum GcmBlendFactor : int
        {
            Zero = 0x00000000,
            One = 0x00000001,

            SrcColor = 0x00000300,
            OneMinusSrcColor = 0x00000301,
            SrcAlpha = 0x00000302,
            OneMinusSrcAlpha = 0x00000303,

            DstAlpha = 0x00000304,
            OneMinusDstAlpha = 0x00000305,
            DstColor = 0x00000306,
            OneMinusDstColor = 0x00000307,
            SrcAlphaSaturate = 0x00000308,

            ConstantColor = 0x00008001,
            OneMinusConstantColor = 0x00008002,
            ConstantAlpha = 0x00008003,
            OneMinusConstantAlpha = 0x00008004,
        }

        internal enum GcmBlendEquation : int
        {
            Add = 0x00008006,
            Min = 0x00008007,
            Max = 0x00008008,
            Subtract = 0x0000800A,
            ReverseSubtract = 0x0000800B,
            ReverseSubtractSigned = 0x0000F005,
            AddSigned = 0x0000F006,
            ReverseAddSigned = 0x0000F007,
        }

        internal enum GcmSwizzleChannel : int
        {
            A = 0,
            R = 1,
            G = 2,
            B = 3,
        }

        // Nv commands

        internal enum NvCommand : int
        {
             Nv40TclNop = 0x00000100,
             Nv40TclVtxCacheInvalidate = 0x00001714,
             Nv40TclVtxCacheInvalidate2 = 0x00001710,

             GcmFlip = 0x0000FEAC,

             Nv406eTclSetRef = 0x00000050,
             Nv406eTclSetCtxDmaSemaphore = 0x00000060,
             Nv406eTclSemaphoreOffset = 0x00000064,
             Nv406eTclSemaphoreAcquire = 0x00000068,
             Nv406eTclSemaphoreRelease = 0x0000006c,

             Nv40TclSemaphoreBackendwriteOffset = 0x00001D6C, // NV40TCL_SEMAPHORE_OFFSET in PSL1GHT
             Nv40TclSemaphoreBackendwriteRelease = 0x00001D70,
             Nv4097TextureReadSemaphoreRelease = 0x00001D74,

             Nv34TclPrimitive3dFogColor = 0x00000370,

             Nv34TclPrimitive3dColorMask = 0x00000324,

             Nv40TclViewportHoriz = 0x00000A00,
             Nv40TclViewportVert = 0x00000A04,
             Nv40TclDepthRange = 0x00000394,

             Nv40TclViewportOffsetX = 0x00000A20 + 0,
             Nv40TclViewportOffsetY = 0x00000A20 + 4,
             Nv40TclViewportOffsetZ = 0x00000A20 + 8,
             Nv40TclViewportOffsetW = 0x00000A20 + 12,

             Nv40TclViewportScaleX = 0x00000A30 + 0,
             Nv40TclViewportScaleY = 0x00000A30 + 4,
             Nv40TclViewportScaleZ = 0x00000A30 + 8,
             Nv40TclViewportScaleW = 0x00000A30 + 12,

             Nv40TclScissorHoriz = 0x000008C0,
             Nv40TclScissorVert = 0x000008C4,
             Nv40TclDepthTestEnable = 0x00000A74,
             Nv40TclDepthFunc = 0x00000A6C,
             Nv40TclShadeModel = 0x00000368,
             Nv40TclDepthWriteEnable = 0x00000A70,
             Nv40TclFrontFace = 0x00001834,

             Nv34TclPrimitive3dDmaInMemory0 = 0x00000184,
             Nv34TclPrimitive3dDmaInMemory1 = 0x00000188,
            //  NV34_TCL_PRIMITIVE_3D_DMA_IN_MEMORY2 = 0x0000018C,
            //  NV34_TCL_PRIMITIVE_3D_DMA_IN_MEMORY3 = 0x00000194,
             Nv34TclPrimitive3dDmaInMemory4 = 0x00000198,
             Nv34TclPrimitive3dDmaInMemory5 = 0x000001A4,
             Nv34TclPrimitive3dDmaInMemory6 = 0x000001A8,
             Nv34TclPrimitive3dDmaInMemory7 = 0x000001AC,
             Nv34TclPrimitive3dDmaInMemory8 = 0x000001B0,

             Nv40TclDmaColor0 = 0x00000194,
             Nv40TclDmaColor1 = 0x0000018C,
             Nv40TclDmaColor2 = 0x000001B4,
             Nv40TclDmaColor3 = 0x000001B8,

             Nv40TclClearValueColor = 0x00001D90,
             Nv40TclClearValueDepth = 0x00001D8C,
             Nv40TclClearBuffers = 0x00001D94,

             Nv40TclShaderWindow = 0x00001D88,

             Nv40TclRtHoriz = 0x00000200,
             Nv40TclRtVert = 0x00000204,
             Nv40TclRtFormat = 0x00000208,
             Nv40TclRtEnable = 0x00000220,
             Nv40TclZetaPitch = 0x0000022c,
             Nv40TclWindowOffset = 0x000002b8,

             Nv40TclColor2Pitch = 0x00000280,
             Nv40TclColor3Pitch = 0x00000284,

             Nv40TclDepthControl = 0x00001D78,

             Nv40TclViewportClipHoriz0 = 0x000002C0, // +0
             Nv40TclViewportClipHoriz1 = 0x000002C8, // +8
             Nv40TclViewportClipHoriz2 = 0x000002D0, // +16
             Nv40TclViewportClipHoriz3 = 0x000002D8, // +24
             Nv40TclViewportClipHoriz4 = 0x000002E0, // +32
             Nv40TclViewportClipHoriz5 = 0x000002E8, // +40
             Nv40TclViewportClipHoriz6 = 0x000002F0, // +48
             Nv40TclViewportClipHoriz7 = 0x000002F8, // +56
            //  NV40TCL_VIEWPORT_CLIP_HORIZ_8 = 0x00000300, // +64

             Nv40TclVpUploadFromId = 0x00001E9c,
             Nv40TclVpStartFromId = 0x00001EA0,
             Nv40TclVpUploadInst = 0x00000B80,
             Nv40TclVpAttribEn = 0x00001FF0,
             Nv40TclVpResultEn = 0x00001FF4,
             Nv40TclTransformTimeout = 0x00001EF8,
             Nv40TclVpUploadConstId = 0x00001EFC,
             Nv40TclVpUploadConstX = 0x00001F00,

             Nv40TclFpAddress = 0x000008E4,
             Nv40TclFpControl = 0X00001D60,
             Nv40TclClipPlaneEnable = 0x00001478,

             Nv40TclVtxfmt0 = 0x00001740,
             Nv40TclVtxfmt1 = 0x00001740 + (1 * 4),
             Nv40TclVtxfmt2 = 0x00001740 + (2 * 4),
             Nv40TclVtxfmt3 = 0x00001740 + (3 * 4),
             Nv40TclVtxfmt4 = 0x00001740 + (4 * 4),
             Nv40TclVtxfmt5 = 0x00001740 + (5 * 4),
             Nv40TclVtxfmt6 = 0x00001740 + (6 * 4),
             Nv40TclVtxfmt7 = 0x00001740 + (7 * 4),
             Nv40TclVtxfmt8 = 0x00001740 + (8 * 4),
             Nv40TclVtxfmt9 = 0x00001740 + (9 * 4),
             Nv40TclVtxfmt10 = 0x00001740 + (10 * 4),
             Nv40TclVtxfmt11 = 0x00001740 + (11 * 4),
             Nv40TclVtxfmt12 = 0x00001740 + (12 * 4),
             Nv40TclVtxfmt13 = 0x00001740 + (13 * 4),
             Nv40TclVtxfmt14 = 0x00001740 + (14 * 4),
             Nv40TclVtxfmt15 = 0x00001740 + (15 * 4),

             Nv40TclVtxbufAddress0 = 0x00001680,
             Nv40TclVtxbufAddress1 = 0x00001680 + (1 * 4),
             Nv40TclVtxbufAddress2 = 0x00001680 + (2 * 4),
             Nv40TclVtxbufAddress3 = 0x00001680 + (3 * 4),
             Nv40TclVtxbufAddress4 = 0x00001680 + (4 * 4),
             Nv40TclVtxbufAddress5 = 0x00001680 + (5 * 4),
             Nv40TclVtxbufAddress6 = 0x00001680 + (6 * 4),
             Nv40TclVtxbufAddress7 = 0x00001680 + (7 * 4),
             Nv40TclVtxbufAddress8 = 0x00001680 + (8 * 4),
             Nv40TclVtxbufAddress9 = 0x00001680 + (9 * 4),
             Nv40TclVtxbufAddress10 = 0x00001680 + (10 * 4),
             Nv40TclVtxbufAddress11 = 0x00001680 + (11 * 4),
             Nv40TclVtxbufAddress12 = 0x00001680 + (12 * 4),
             Nv40TclVtxbufAddress13 = 0x00001680 + (13 * 4),
             Nv40TclVtxbufAddress14 = 0x00001680 + (14 * 4),
             Nv40TclVtxbufAddress15 = 0x00001680 + (15 * 4),

             Nv40TclVbIndexBatchOffset = 0x0000181C,

             Nv40TclBeginEnd = 0x00001808,
             Nv40TclVbIndexBatchDraw = 0x00001824,
             Nv40TclVbVertexBatch = 0x00001814,

             Nv40TclTexCoordControl = 0x00000B40,

             Nv3062SetObject = 0x00006000,
             Nv3062SetContextDmaNotifies = 0x00006180,
             Nv3062SetContextDmaImageSource = 0x00006184,
             Nv3062SetContextDmaImageDestin = 0x00006188,
             Nv3062SetColorFormat = 0x00006300,
             Nv3062SetPitch = 0x00006304,
             Nv3062SetOffsetSource = 0x00006308,
             Nv3062SetOffsetDestin = 0x0000630C,

             Nv308aPoint = 0x0000A304,
             Nv308aSizeOut = 0x0000A308,
             Nv308aColor = 0x0000A400,

             Nv40TclBlendEnable = 0x00000310,
             Nv40TclBlendFuncSrc = 0x00000314,
             Nv40TclBlendFuncDst = 0x00000318,
             Nv40TclBlendColor = 0x0000031C,
             Nv40TclBlendEquation = 0x00000320,
             Nv40TclColorLogicOpEnable = 0x00000374,
             Nv40TclColorLogicOp = 0x00000378,


            // In PSL1GHT TEX_OFFSET and TEX_FORMAT are considered one command with 2 parameters
            // But we need to seperate them
             Nv40TclTexOffset0 = 0x00001A00 + 32 * 0,
             Nv40TclTexOffset1 = 0x00001A00 + 32 * 1,
             Nv40TclTexOffset2 = 0x00001A00 + 32 * 2,
             Nv40TclTexOffset3 = 0x00001A00 + 32 * 3,
             Nv40TclTexOffset4 = 0x00001A00 + 32 * 4,
             Nv40TclTexOffset5 = 0x00001A00 + 32 * 5,
             Nv40TclTexOffset6 = 0x00001A00 + 32 * 6,
             Nv40TclTexOffset7 = 0x00001A00 + 32 * 7,
             Nv40TclTexOffset8 = 0x00001A00 + 32 * 8,
             Nv40TclTexOffset9 = 0x00001A00 + 32 * 9,
             Nv40TclTexOffset10 = 0x00001A00 + 32 * 10,
             Nv40TclTexOffset11 = 0x00001A00 + 32 * 11,
             Nv40TclTexOffset12 = 0x00001A00 + 32 * 12,
             Nv40TclTexOffset13 = 0x00001A00 + 32 * 13,
             Nv40TclTexOffset14 = 0x00001A00 + 32 * 14,
             Nv40TclTexOffset15 = 0x00001A00 + 32 * 15,

             Nv40TclTexFormat0 = 0x00001A04 + 32 * 0,
             Nv40TclTexFormat1 = 0x00001A04 + 32 * 1,
             Nv40TclTexFormat2 = 0x00001A04 + 32 * 2,
             Nv40TclTexFormat3 = 0x00001A04 + 32 * 3,
             Nv40TclTexFormat4 = 0x00001A04 + 32 * 4,
             Nv40TclTexFormat5 = 0x00001A04 + 32 * 5,
             Nv40TclTexFormat6 = 0x00001A04 + 32 * 6,
             Nv40TclTexFormat7 = 0x00001A04 + 32 * 7,
             Nv40TclTexFormat8 = 0x00001A04 + 32 * 8,
             Nv40TclTexFormat9 = 0x00001A04 + 32 * 9,
             Nv40TclTexFormat10 = 0x00001A04 + 32 * 10,
             Nv40TclTexFormat11 = 0x00001A04 + 32 * 11,
             Nv40TclTexFormat12 = 0x00001A04 + 32 * 12,
             Nv40TclTexFormat13 = 0x00001A04 + 32 * 13,
             Nv40TclTexFormat14 = 0x00001A04 + 32 * 14,
             Nv40TclTexFormat15 = 0x00001A04 + 32 * 15,

             Nv40TclTexWrap0 = 0x00001A08 + 32 * 0,
             Nv40TclTexWrap1 = 0x00001A08 + 32 * 1,
             Nv40TclTexWrap2 = 0x00001A08 + 32 * 2,
             Nv40TclTexWrap3 = 0x00001A08 + 32 * 3,
             Nv40TclTexWrap4 = 0x00001A08 + 32 * 4,
             Nv40TclTexWrap5 = 0x00001A08 + 32 * 5,
             Nv40TclTexWrap6 = 0x00001A08 + 32 * 6,
             Nv40TclTexWrap7 = 0x00001A08 + 32 * 7,
             Nv40TclTexWrap8 = 0x00001A08 + 32 * 8,
             Nv40TclTexWrap9 = 0x00001A08 + 32 * 9,
             Nv40TclTexWrap10 = 0x00001A08 + 32 * 10,
             Nv40TclTexWrap11 = 0x00001A08 + 32 * 11,
             Nv40TclTexWrap12 = 0x00001A08 + 32 * 12,
             Nv40TclTexWrap13 = 0x00001A08 + 32 * 13,
             Nv40TclTexWrap14 = 0x00001A08 + 32 * 14,
             Nv40TclTexWrap15 = 0x00001A08 + 32 * 15,

            // Control 0
             Nv40TclTexEnable0 = 0x00001A0C + 32 * 0,
             Nv40TclTexEnable1 = 0x00001A0C + 32 * 1,
             Nv40TclTexEnable2 = 0x00001A0C + 32 * 2,
             Nv40TclTexEnable3 = 0x00001A0C + 32 * 3,
             Nv40TclTexEnable4 = 0x00001A0C + 32 * 4,
             Nv40TclTexEnable5 = 0x00001A0C + 32 * 5,
             Nv40TclTexEnable6 = 0x00001A0C + 32 * 6,
             Nv40TclTexEnable7 = 0x00001A0C + 32 * 7,
             Nv40TclTexEnable8 = 0x00001A0C + 32 * 8,
             Nv40TclTexEnable9 = 0x00001A0C + 32 * 9,
             Nv40TclTexEnable10 = 0x00001A0C + 32 * 10,
             Nv40TclTexEnable11 = 0x00001A0C + 32 * 11,
             Nv40TclTexEnable12 = 0x00001A0C + 32 * 12,
             Nv40TclTexEnable13 = 0x00001A0C + 32 * 13,
             Nv40TclTexEnable14 = 0x00001A0C + 32 * 14,
             Nv40TclTexEnable15 = 0x00001A0C + 32 * 15,

            // Control 1
             Nv40TclTexSwizzle0 = 0x00001A10 + 32 * 0,
             Nv40TclTexSwizzle1 = 0x00001A10 + 32 * 1,
             Nv40TclTexSwizzle2 = 0x00001A10 + 32 * 2,
             Nv40TclTexSwizzle3 = 0x00001A10 + 32 * 3,
             Nv40TclTexSwizzle4 = 0x00001A10 + 32 * 4,
             Nv40TclTexSwizzle5 = 0x00001A10 + 32 * 5,
             Nv40TclTexSwizzle6 = 0x00001A10 + 32 * 6,
             Nv40TclTexSwizzle7 = 0x00001A10 + 32 * 7,
             Nv40TclTexSwizzle8 = 0x00001A10 + 32 * 8,
             Nv40TclTexSwizzle9 = 0x00001A10 + 32 * 9,
             Nv40TclTexSwizzle10 = 0x00001A10 + 32 * 10,
             Nv40TclTexSwizzle11 = 0x00001A10 + 32 * 11,
             Nv40TclTexSwizzle12 = 0x00001A10 + 32 * 12,
             Nv40TclTexSwizzle13 = 0x00001A10 + 32 * 13,
             Nv40TclTexSwizzle14 = 0x00001A10 + 32 * 14,
             Nv40TclTexSwizzle15 = 0x00001A10 + 32 * 15,

             Nv40TclTexFilter0 = 0x00001A14 + 32 * 0,
             Nv40TclTexFilter1 = 0x00001A14 + 32 * 1,
             Nv40TclTexFilter2 = 0x00001A14 + 32 * 2,
             Nv40TclTexFilter3 = 0x00001A14 + 32 * 3,
             Nv40TclTexFilter4 = 0x00001A14 + 32 * 4,
             Nv40TclTexFilter5 = 0x00001A14 + 32 * 5,
             Nv40TclTexFilter6 = 0x00001A14 + 32 * 6,
             Nv40TclTexFilter7 = 0x00001A14 + 32 * 7,
             Nv40TclTexFilter8 = 0x00001A14 + 32 * 8,
             Nv40TclTexFilter9 = 0x00001A14 + 32 * 9,
             Nv40TclTexFilter10 = 0x00001A14 + 32 * 10,
             Nv40TclTexFilter11 = 0x00001A14 + 32 * 11,
             Nv40TclTexFilter12 = 0x00001A14 + 32 * 12,
             Nv40TclTexFilter13 = 0x00001A14 + 32 * 13,
             Nv40TclTexFilter14 = 0x00001A14 + 32 * 14,
             Nv40TclTexFilter15 = 0x00001A14 + 32 * 15,

             Nv40TclTexSize00 = 0x00001A18 + 32 * 0,
             Nv40TclTexSize01 = 0x00001A18 + 32 * 1,
             Nv40TclTexSize02 = 0x00001A18 + 32 * 2,
             Nv40TclTexSize03 = 0x00001A18 + 32 * 3,
             Nv40TclTexSize04 = 0x00001A18 + 32 * 4,
             Nv40TclTexSize05 = 0x00001A18 + 32 * 5,
             Nv40TclTexSize06 = 0x00001A18 + 32 * 6,
             Nv40TclTexSize07 = 0x00001A18 + 32 * 7,
             Nv40TclTexSize08 = 0x00001A18 + 32 * 8,
             Nv40TclTexSize09 = 0x00001A18 + 32 * 9,
             Nv40TclTexSize010 = 0x00001A18 + 32 * 10,
             Nv40TclTexSize011 = 0x00001A18 + 32 * 11,
             Nv40TclTexSize012 = 0x00001A18 + 32 * 12,
             Nv40TclTexSize013 = 0x00001A18 + 32 * 13,
             Nv40TclTexSize014 = 0x00001A18 + 32 * 14,
             Nv40TclTexSize015 = 0x00001A18 + 32 * 15,

             Nv40TclTexSize10 = 0x00001840 + 4 * 0,
             Nv40TclTexSize11 = 0x00001840 + 4 * 1,
             Nv40TclTexSize12 = 0x00001840 + 4 * 2,
             Nv40TclTexSize13 = 0x00001840 + 4 * 3,
             Nv40TclTexSize14 = 0x00001840 + 4 * 4,
             Nv40TclTexSize15 = 0x00001840 + 4 * 5,
             Nv40TclTexSize16 = 0x00001840 + 4 * 6,
             Nv40TclTexSize17 = 0x00001840 + 4 * 7,
             Nv40TclTexSize18 = 0x00001840 + 4 * 8,
             Nv40TclTexSize19 = 0x00001840 + 4 * 9,
             Nv40TclTexSize110 = 0x00001840 + 4 * 10,
             Nv40TclTexSize111 = 0x00001840 + 4 * 11,
             Nv40TclTexSize112 = 0x00001840 + 4 * 12,
             Nv40TclTexSize113 = 0x00001840 + 4 * 13,
             Nv40TclTexSize114 = 0x00001840 + 4 * 14,
             Nv40TclTexSize115 = 0x00001840 + 4 * 15,

            // Immediate vertex data - vec2
             Nv40TclVtxAttr2f0 = 0x00001880 + 0 * 8,
             Nv40TclVtxAttr2f1 = 0x00001880 + 1 * 8,
             Nv40TclVtxAttr2f2 = 0x00001880 + 2 * 8,
             Nv40TclVtxAttr2f3 = 0x00001880 + 3 * 8,
             Nv40TclVtxAttr2f4 = 0x00001880 + 4 * 8,
             Nv40TclVtxAttr2f5 = 0x00001880 + 5 * 8,
             Nv40TclVtxAttr2f6 = 0x00001880 + 6 * 8,
             Nv40TclVtxAttr2f7 = 0x00001880 + 7 * 8,
             Nv40TclVtxAttr2f8 = 0x00001880 + 8 * 8,
             Nv40TclVtxAttr2f9 = 0x00001880 + 9 * 8,
             Nv40TclVtxAttr2f10 = 0x00001880 + 10 * 8,
             Nv40TclVtxAttr2f11 = 0x00001880 + 11 * 8,
             Nv40TclVtxAttr2f12 = 0x00001880 + 12 * 8,
             Nv40TclVtxAttr2f13 = 0x00001880 + 13 * 8,
             Nv40TclVtxAttr2f14 = 0x00001880 + 14 * 8,

            // Immediate vertex data - vec4
             Nv40TclVtxAttr4f0 = 0x00001C00 + 0 * 16,
             Nv40TclVtxAttr4f1 = 0x00001C00 + 1 * 16,
             Nv40TclVtxAttr4f2 = 0x00001C00 + 2 * 16,
             Nv40TclVtxAttr4f3 = 0x00001C00 + 3 * 16,
             Nv40TclVtxAttr4f4 = 0x00001C00 + 4 * 16,
             Nv40TclVtxAttr4f5 = 0x00001C00 + 5 * 16,
             Nv40TclVtxAttr4f6 = 0x00001C00 + 6 * 16,
             Nv40TclVtxAttr4f7 = 0x00001C00 + 7 * 16,
             Nv40TclVtxAttr4f8 = 0x00001C00 + 8 * 16,
             Nv40TclVtxAttr4f9 = 0x00001C00 + 9 * 16,
             Nv40TclVtxAttr4f10 = 0x00001C00 + 10 * 16,
             Nv40TclVtxAttr4f11 = 0x00001C00 + 11 * 16,
             Nv40TclVtxAttr4f12 = 0x00001C00 + 12 * 16,
             Nv40TclVtxAttr4f13 = 0x00001C00 + 13 * 16,
             Nv40TclVtxAttr4f14 = 0x00001C00 + 14 * 16,

             Nv40TclTexCacheCtl = 0x00001FD8,

             Nv40TclPolygonOffsetFillEnable = 0x00000A68,
             Nv40TclPolygonOffsetFactor = 0x00000A78,
             Nv40TclCullFace = 0x00001830,
             Nv40TclCullFaceEnable = 0x0000183C,
             Nv40TclStencilBackEnable = 0x00000328,
             Nv40TclPolygonModeFront = 0x00001828,
             Nv40TclDepthBoundsMin = 0x00000384,
             Nv40TclDepthBoundsTestEnable = 0x00000380,
             Nv40TclAntiAliasingControl = 0x00001D7C,

             Nv303dAlphaFuncEnable = 0x00000304,
             Nv303dFogEnable = 0x0000036C,

             Nv40TclFpPacker = 0x00001fec,
             Nv40TclDividerFrequencyOp = 0x00001fc0,
        }
    }
}
