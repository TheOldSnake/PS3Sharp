using PS3Sharp.Cell.Ppu.Interpreter;
using PS3Sharp.Common;
using System.Numerics;
using System.Runtime.CompilerServices;
using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {
        internal void HandleInstruction(RsxCommand command, ref CellGcmCtrlRegister ctrl)
        {
            // Create a fifo command
            uint parameterAddress = _cellGcmSys.IoToEa(ctrl.Get);
            RsxFifoCommand fifo = new(command, parameterAddress, _memoryManager);

            // Update get
            ctrl.Get += (uint)command.MethodCount * 4;

            // TODO: Lookup table
            while (!fifo.IsCompleted)
            {
                switch (fifo.CurrentCommand)
                {
                    case NvCommand.Nv40TclNop:                  /* NOP */
                    case NvCommand.Nv40TclVtxCacheInvalidate:   /* NOP?? */
                    case NvCommand.Nv40TclVtxCacheInvalidate2:  /* NOP?? */

                    case NvCommand.Nv40TclPolygonOffsetFillEnable:
                    case NvCommand.Nv40TclPolygonOffsetFactor:
                    case NvCommand.Nv40TclCullFace:
                    case NvCommand.Nv40TclCullFaceEnable:
                    case NvCommand.Nv40TclStencilBackEnable:
                    case NvCommand.Nv40TclFpPacker:
                    case NvCommand.Nv40TclPolygonModeFront:
                    case NvCommand.Nv40TclDepthBoundsMin:
                    case NvCommand.Nv40TclDepthBoundsTestEnable:
                    case NvCommand.Nv40TclAntiAliasingControl:
                    case NvCommand.Nv303dAlphaFuncEnable:
                    case NvCommand.Nv303dFogEnable:

                        fifo.ClearFifo();
                        break;

                    case NvCommand.GcmFlip:
                        Flip(ref fifo);
                        break;

                    case NvCommand.Nv406eTclSetRef:
                        SetRef(ref fifo);
                        break;

                    case NvCommand.Nv406eTclSemaphoreOffset:
                    case NvCommand.Nv40TclSemaphoreBackendwriteOffset:
                        SemaphoreBackendwriteOffset(ref fifo);
                        break;

                    case NvCommand.Nv406eTclSetCtxDmaSemaphore:
                        SET_CTX_DMA_SEMAPHORE(ref fifo);
                        break;

                    case NvCommand.Nv40TclSemaphoreBackendwriteRelease:
                        SemaphoreBackendwriteRelease(ref fifo);
                        break;

                    case NvCommand.Nv406eTclSemaphoreAcquire:
                        SemaphoreAcquire(ref fifo);
                        break;

                    case NvCommand.Nv406eTclSemaphoreRelease:
                    case NvCommand.Nv4097TextureReadSemaphoreRelease:
                        SemaphoreRelease(ref fifo);
                        break;

                    case NvCommand.Nv34TclPrimitive3dColorMask:
                        Primitive3DColorMask(ref fifo);
                        break;

                    case NvCommand.Nv34TclPrimitive3dFogColor:
                        Primitive3DFogColor(ref fifo);
                        break;

                    case NvCommand.Nv40TclViewportHoriz:
                        ViewPortHorizontal(ref fifo);
                        break;

                    case NvCommand.Nv40TclViewportVert:
                        ViewPortVertical(ref fifo);
                        break;

                    case NvCommand.Nv40TclDepthRange:
                        DepthRange(ref fifo);
                        break;

                    case NvCommand.Nv40TclViewportOffsetX:
                    case NvCommand.Nv40TclViewportOffsetY:
                    case NvCommand.Nv40TclViewportOffsetZ:
                    case NvCommand.Nv40TclViewportOffsetW:
                        ViewPortOffset(ref fifo);
                        break;

                    case NvCommand.Nv40TclViewportScaleX:
                    case NvCommand.Nv40TclViewportScaleY:
                    case NvCommand.Nv40TclViewportScaleZ:
                    case NvCommand.Nv40TclViewportScaleW:
                        ViewPortScale(ref fifo);
                        break;

                    case NvCommand.Nv40TclScissorHoriz:
                        ScissorHorizontal(ref fifo);
                        break;

                    case NvCommand.Nv40TclScissorVert:
                        ScissorVertical(ref fifo);
                        break;

                    case NvCommand.Nv40TclDepthTestEnable:
                        DepthTestEnable(ref fifo);
                        break;

                    case NvCommand.Nv40TclDepthFunc:
                        DepthFunction(ref fifo);
                        break;

                    case NvCommand.Nv40TclShadeModel:
                        ShadeModel(ref fifo);
                        break;

                    case NvCommand.Nv40TclDepthWriteEnable:
                        DepthWriteEnable(ref fifo);
                        break;

                    case NvCommand.Nv40TclFrontFace:
                        FrontFace(ref fifo);
                        break;

                    case NvCommand.Nv40TclDmaColor0:
                    case NvCommand.Nv40TclDmaColor1:
                    case NvCommand.Nv40TclDmaColor2:
                    case NvCommand.Nv40TclDmaColor3:
                        DMAColor(ref fifo);
                        break;

                    case NvCommand.Nv34TclPrimitive3dDmaInMemory0:
                    case NvCommand.Nv34TclPrimitive3dDmaInMemory1:
                    //   case NvCommand.NV34_TCL_PRIMITIVE_3D_DMA_IN_MEMORY2:
                    //   case NvCommand.NV34_TCL_PRIMITIVE_3D_DMA_IN_MEMORY3:
                    case NvCommand.Nv34TclPrimitive3dDmaInMemory4:
                    case NvCommand.Nv34TclPrimitive3dDmaInMemory5:
                    case NvCommand.Nv34TclPrimitive3dDmaInMemory6:
                    case NvCommand.Nv34TclPrimitive3dDmaInMemory7:
                    case NvCommand.Nv34TclPrimitive3dDmaInMemory8:
                        Primitive_3D_DMA_In_Memory(ref fifo);
                        break;

                    case NvCommand.Nv40TclRtFormat:
                        RTFormat(ref fifo);
                        break;

                    case NvCommand.Nv40TclZetaPitch:
                        ZetaPitch(ref fifo);
                        break;

                    case NvCommand.Nv40TclColor2Pitch:
                        Color2Pitch(ref fifo);
                        break;

                    case NvCommand.Nv40TclColor3Pitch:
                        Color3Pitch(ref fifo);
                        break;

                    case NvCommand.Nv40TclRtEnable:
                        RTEnable(ref fifo);
                        break;

                    case NvCommand.Nv40TclWindowOffset:
                        WindowOffset(ref fifo);
                        break;

                    case NvCommand.Nv40TclRtHoriz:
                        RTHorizontal(ref fifo);
                        break;

                    case NvCommand.Nv40TclRtVert:
                        RTVertical(ref fifo);
                        break;

                    case NvCommand.Nv40TclShaderWindow:
                        ShaderWindow(ref fifo);
                        break;

                    case NvCommand.Nv40TclClearValueColor:
                        ClearValueColor(ref fifo);
                        break;

                    case NvCommand.Nv40TclClearValueDepth:
                        ClearValueDepth(ref fifo);
                        break;

                    case NvCommand.Nv40TclClearBuffers:
                        ClearBuffers(ref fifo);
                        break;

                    case NvCommand.Nv40TclDepthControl:
                        DepthControl(ref fifo);
                        break;

                    case NvCommand.Nv40TclViewportClipHoriz0:
                    case NvCommand.Nv40TclViewportClipHoriz1:
                    case NvCommand.Nv40TclViewportClipHoriz2:
                    case NvCommand.Nv40TclViewportClipHoriz3:
                    case NvCommand.Nv40TclViewportClipHoriz4:
                    case NvCommand.Nv40TclViewportClipHoriz5:
                    case NvCommand.Nv40TclViewportClipHoriz6:
                    case NvCommand.Nv40TclViewportClipHoriz7:
                        ViewPortClipHorizontal(ref fifo);
                        break;

                    case NvCommand.Nv40TclVpUploadFromId:
                        VP_UploadFromID(ref fifo);
                        break;

                    case NvCommand.Nv40TclVpStartFromId:
                        VP_StartFromID(ref fifo);
                        break;

                    case NvCommand.Nv40TclVpUploadInst:
                        VP_UploadInstructions(ref fifo);
                        break;

                    case NvCommand.Nv40TclVpAttribEn:
                        VP_AttributeEnable(ref fifo);
                        break;

                    case NvCommand.Nv40TclVpResultEn:
                        VP_ResultEnable(ref fifo);
                        break;

                    case NvCommand.Nv40TclTransformTimeout:
                        TransformTimeout(ref fifo);
                        break;

                    case NvCommand.Nv40TclVpUploadConstId:
                        VP_UploadConstantID(ref fifo);
                        break;

                    case NvCommand.Nv40TclVpUploadConstX:
                        VP_UploadConstantX(ref fifo);
                        break;

                    case NvCommand.Nv40TclFpAddress:
                        FP_Address(ref fifo);
                        break;

                    case NvCommand.Nv40TclFpControl:
                        FP_Control(ref fifo);
                        break;

                    case NvCommand.Nv40TclClipPlaneEnable:
                        ClipPlaneEnable(ref fifo);
                        break;

                    case NvCommand.Nv40TclTexCoordControl:
                    case NvCommand.Nv40TclTexCoordControl + 4:
                        TexCoordControl(ref fifo);
                        break;

                    case NvCommand.Nv3062SetContextDmaImageDestin:
                        SetContextDMAImageDest(ref fifo);
                        break;

                    case NvCommand.Nv3062SetOffsetDestin:
                        SetOffsetDest(ref fifo);
                        break;

                    case NvCommand.Nv3062SetColorFormat:
                        SetColorFormat(ref fifo);
                        break;

                    case NvCommand.Nv308aPoint:
                        Point_Position(ref fifo);
                        break;

                    case NvCommand.Nv308aSizeOut:
                        SizeOut(ref fifo);
                        break;

                    case NvCommand.Nv308aColor:
                        Point_Color(ref fifo);
                        break;

                    case NvCommand.Nv40TclBlendEnable:
                        BlendEnable(ref fifo);
                        break;

                    case NvCommand.Nv40TclBlendFuncSrc:
                        BlendFunctionSRC(ref fifo);
                        break;

                    case NvCommand.Nv40TclBlendFuncDst:
                        BlendFunctionDST(ref fifo);
                        break;

                    case NvCommand.Nv40TclBlendColor:
                        BlendColor(ref fifo);
                        break;

                    case NvCommand.Nv40TclBlendEquation:
                        BlendEquation(ref fifo);
                        break;

                    case NvCommand.Nv40TclColorLogicOpEnable:
                        ColorLogicOPEnable(ref fifo);
                        break;

                    case NvCommand.Nv40TclColorLogicOp:
                        ColorLogicOP(ref fifo);
                        break;

                    case NvCommand.Nv40TclTexOffset0:
                    case NvCommand.Nv40TclTexOffset1:
                    case NvCommand.Nv40TclTexOffset2:
                    case NvCommand.Nv40TclTexOffset3:
                    case NvCommand.Nv40TclTexOffset4:
                    case NvCommand.Nv40TclTexOffset5:
                    case NvCommand.Nv40TclTexOffset6:
                    case NvCommand.Nv40TclTexOffset7:
                    case NvCommand.Nv40TclTexOffset8:
                    case NvCommand.Nv40TclTexOffset9:
                    case NvCommand.Nv40TclTexOffset10:
                    case NvCommand.Nv40TclTexOffset11:
                    case NvCommand.Nv40TclTexOffset12:
                    case NvCommand.Nv40TclTexOffset13:
                    case NvCommand.Nv40TclTexOffset14:
                    case NvCommand.Nv40TclTexOffset15:
                        TexOffset(ref fifo);
                        break;

                    case NvCommand.Nv40TclTexFormat0:
                    case NvCommand.Nv40TclTexFormat1:
                    case NvCommand.Nv40TclTexFormat2:
                    case NvCommand.Nv40TclTexFormat3:
                    case NvCommand.Nv40TclTexFormat4:
                    case NvCommand.Nv40TclTexFormat5:
                    case NvCommand.Nv40TclTexFormat6:
                    case NvCommand.Nv40TclTexFormat7:
                    case NvCommand.Nv40TclTexFormat8:
                    case NvCommand.Nv40TclTexFormat9:
                    case NvCommand.Nv40TclTexFormat10:
                    case NvCommand.Nv40TclTexFormat11:
                    case NvCommand.Nv40TclTexFormat12:
                    case NvCommand.Nv40TclTexFormat13:
                    case NvCommand.Nv40TclTexFormat14:
                    case NvCommand.Nv40TclTexFormat15:
                        TexFormat(ref fifo);
                        break;

                    case NvCommand.Nv40TclTexSwizzle0:
                    case NvCommand.Nv40TclTexSwizzle1:
                    case NvCommand.Nv40TclTexSwizzle2:
                    case NvCommand.Nv40TclTexSwizzle3:
                    case NvCommand.Nv40TclTexSwizzle4:
                    case NvCommand.Nv40TclTexSwizzle5:
                    case NvCommand.Nv40TclTexSwizzle6:
                    case NvCommand.Nv40TclTexSwizzle7:
                    case NvCommand.Nv40TclTexSwizzle8:
                    case NvCommand.Nv40TclTexSwizzle9:
                    case NvCommand.Nv40TclTexSwizzle10:
                    case NvCommand.Nv40TclTexSwizzle11:
                    case NvCommand.Nv40TclTexSwizzle12:
                    case NvCommand.Nv40TclTexSwizzle13:
                    case NvCommand.Nv40TclTexSwizzle14:
                    case NvCommand.Nv40TclTexSwizzle15:
                        TesSwizzle(ref fifo);
                        break;

                    case NvCommand.Nv40TclTexSize00:
                    case NvCommand.Nv40TclTexSize01:
                    case NvCommand.Nv40TclTexSize02:
                    case NvCommand.Nv40TclTexSize03:
                    case NvCommand.Nv40TclTexSize04:
                    case NvCommand.Nv40TclTexSize05:
                    case NvCommand.Nv40TclTexSize06:
                    case NvCommand.Nv40TclTexSize07:
                    case NvCommand.Nv40TclTexSize08:
                    case NvCommand.Nv40TclTexSize09:
                    case NvCommand.Nv40TclTexSize010:
                    case NvCommand.Nv40TclTexSize011:
                    case NvCommand.Nv40TclTexSize012:
                    case NvCommand.Nv40TclTexSize013:
                    case NvCommand.Nv40TclTexSize014:
                    case NvCommand.Nv40TclTexSize015:
                        TexSize0(ref fifo);
                        break;

                    case NvCommand.Nv40TclTexSize10:
                    case NvCommand.Nv40TclTexSize11:
                    case NvCommand.Nv40TclTexSize12:
                    case NvCommand.Nv40TclTexSize13:
                    case NvCommand.Nv40TclTexSize14:
                    case NvCommand.Nv40TclTexSize15:
                    case NvCommand.Nv40TclTexSize16:
                    case NvCommand.Nv40TclTexSize17:
                    case NvCommand.Nv40TclTexSize18:
                    case NvCommand.Nv40TclTexSize19:
                    case NvCommand.Nv40TclTexSize110:
                    case NvCommand.Nv40TclTexSize111:
                    case NvCommand.Nv40TclTexSize112:
                    case NvCommand.Nv40TclTexSize113:
                    case NvCommand.Nv40TclTexSize114:
                    case NvCommand.Nv40TclTexSize115:
                        TexSize1(ref fifo);
                        break;


                    case NvCommand.Nv40TclTexEnable0:
                    case NvCommand.Nv40TclTexEnable1:
                    case NvCommand.Nv40TclTexEnable2:
                    case NvCommand.Nv40TclTexEnable3:
                    case NvCommand.Nv40TclTexEnable4:
                    case NvCommand.Nv40TclTexEnable5:
                    case NvCommand.Nv40TclTexEnable6:
                    case NvCommand.Nv40TclTexEnable7:
                    case NvCommand.Nv40TclTexEnable8:
                    case NvCommand.Nv40TclTexEnable9:
                    case NvCommand.Nv40TclTexEnable10:
                    case NvCommand.Nv40TclTexEnable11:
                    case NvCommand.Nv40TclTexEnable12:
                    case NvCommand.Nv40TclTexEnable13:
                    case NvCommand.Nv40TclTexEnable14:
                    case NvCommand.Nv40TclTexEnable15:
                        TexEnable(ref fifo);
                        break;

                    case NvCommand.Nv40TclTexFilter0:
                    case NvCommand.Nv40TclTexFilter1:
                    case NvCommand.Nv40TclTexFilter2:
                    case NvCommand.Nv40TclTexFilter3:
                    case NvCommand.Nv40TclTexFilter4:
                    case NvCommand.Nv40TclTexFilter5:
                    case NvCommand.Nv40TclTexFilter6:
                    case NvCommand.Nv40TclTexFilter7:
                    case NvCommand.Nv40TclTexFilter8:
                    case NvCommand.Nv40TclTexFilter9:
                    case NvCommand.Nv40TclTexFilter10:
                    case NvCommand.Nv40TclTexFilter11:
                    case NvCommand.Nv40TclTexFilter12:
                    case NvCommand.Nv40TclTexFilter13:
                    case NvCommand.Nv40TclTexFilter14:
                    case NvCommand.Nv40TclTexFilter15:
                        TexFilter(ref fifo);
                        break;

                    case NvCommand.Nv40TclTexWrap0:
                    case NvCommand.Nv40TclTexWrap1:
                    case NvCommand.Nv40TclTexWrap2:
                    case NvCommand.Nv40TclTexWrap3:
                    case NvCommand.Nv40TclTexWrap4:
                    case NvCommand.Nv40TclTexWrap5:
                    case NvCommand.Nv40TclTexWrap6:
                    case NvCommand.Nv40TclTexWrap7:
                    case NvCommand.Nv40TclTexWrap8:
                    case NvCommand.Nv40TclTexWrap9:
                    case NvCommand.Nv40TclTexWrap10:
                    case NvCommand.Nv40TclTexWrap11:
                    case NvCommand.Nv40TclTexWrap12:
                    case NvCommand.Nv40TclTexWrap13:
                    case NvCommand.Nv40TclTexWrap14:
                    case NvCommand.Nv40TclTexWrap15:
                        TexWrap(ref fifo);
                        break;

                    case NvCommand.Nv40TclTexCacheCtl:
                        TexCacheCtl(ref fifo);
                        break;

                    case NvCommand.Nv40TclVtxfmt0:
                    case NvCommand.Nv40TclVtxfmt1:
                    case NvCommand.Nv40TclVtxfmt2:
                    case NvCommand.Nv40TclVtxfmt3:
                    case NvCommand.Nv40TclVtxfmt4:
                    case NvCommand.Nv40TclVtxfmt5:
                    case NvCommand.Nv40TclVtxfmt6:
                    case NvCommand.Nv40TclVtxfmt7:
                    case NvCommand.Nv40TclVtxfmt8:
                    case NvCommand.Nv40TclVtxfmt9:
                    case NvCommand.Nv40TclVtxfmt10:
                    case NvCommand.Nv40TclVtxfmt11:
                    case NvCommand.Nv40TclVtxfmt12:
                    case NvCommand.Nv40TclVtxfmt13:
                    case NvCommand.Nv40TclVtxfmt14:
                    case NvCommand.Nv40TclVtxfmt15:
                        VertexFormat(ref fifo);
                        break;

                    case NvCommand.Nv40TclVtxbufAddress0:
                    case NvCommand.Nv40TclVtxbufAddress1:
                    case NvCommand.Nv40TclVtxbufAddress2:
                    case NvCommand.Nv40TclVtxbufAddress3:
                    case NvCommand.Nv40TclVtxbufAddress4:
                    case NvCommand.Nv40TclVtxbufAddress5:
                    case NvCommand.Nv40TclVtxbufAddress6:
                    case NvCommand.Nv40TclVtxbufAddress7:
                    case NvCommand.Nv40TclVtxbufAddress8:
                    case NvCommand.Nv40TclVtxbufAddress9:
                    case NvCommand.Nv40TclVtxbufAddress10:
                    case NvCommand.Nv40TclVtxbufAddress11:
                    case NvCommand.Nv40TclVtxbufAddress12:
                    case NvCommand.Nv40TclVtxbufAddress13:
                    case NvCommand.Nv40TclVtxbufAddress14:
                    case NvCommand.Nv40TclVtxbufAddress15:
                        VertexBufferAddress(ref fifo);
                        break;

                    case NvCommand.Nv40TclVtxAttr2f0:
                    case NvCommand.Nv40TclVtxAttr2f1:
                    case NvCommand.Nv40TclVtxAttr2f2:
                    case NvCommand.Nv40TclVtxAttr2f3:
                    case NvCommand.Nv40TclVtxAttr2f4:
                    case NvCommand.Nv40TclVtxAttr2f5:
                    case NvCommand.Nv40TclVtxAttr2f6:
                    case NvCommand.Nv40TclVtxAttr2f7:
                    case NvCommand.Nv40TclVtxAttr2f8:
                    case NvCommand.Nv40TclVtxAttr2f9:
                    case NvCommand.Nv40TclVtxAttr2f10:
                    case NvCommand.Nv40TclVtxAttr2f11:
                    case NvCommand.Nv40TclVtxAttr2f12:
                    case NvCommand.Nv40TclVtxAttr2f13:
                    case NvCommand.Nv40TclVtxAttr2f14:
                        VertexImmediate2F(ref fifo);
                        break;

                    case NvCommand.Nv40TclVtxAttr4f0:
                    case NvCommand.Nv40TclVtxAttr4f1:
                    case NvCommand.Nv40TclVtxAttr4f2:
                    case NvCommand.Nv40TclVtxAttr4f3:
                    case NvCommand.Nv40TclVtxAttr4f4:
                    case NvCommand.Nv40TclVtxAttr4f5:
                    case NvCommand.Nv40TclVtxAttr4f6:
                    case NvCommand.Nv40TclVtxAttr4f7:
                    case NvCommand.Nv40TclVtxAttr4f8:
                    case NvCommand.Nv40TclVtxAttr4f9:
                    case NvCommand.Nv40TclVtxAttr4f10:
                    case NvCommand.Nv40TclVtxAttr4f11:
                    case NvCommand.Nv40TclVtxAttr4f12:
                    case NvCommand.Nv40TclVtxAttr4f13:
                    case NvCommand.Nv40TclVtxAttr4f14:
                        VertexImmediate4F(ref fifo);
                        break;

                    case NvCommand.Nv40TclVbIndexBatchOffset:
                        IndexBatchOffset(ref fifo);
                        break;

                    case NvCommand.Nv40TclBeginEnd:
                        BeginEnd(ref fifo);
                        break;

                    case NvCommand.Nv40TclVbIndexBatchDraw:
                        IndexBatchDraw(ref fifo);
                        break;

                    case NvCommand.Nv40TclVbVertexBatch:
                        VertexBatchDraw(ref fifo);
                        break;

                    case NvCommand.Nv40TclDividerFrequencyOp:
                        DividerFrequencyOp(ref fifo);
                        break;

                    default:
                        //Console.WriteLine($"[RSX] Unknown MethodRegister: {methodRegister:X} raw = {command.Raw:X8} param_count = {param.Count}");
                        fifo.ClearFifo();
                        break;
                }

                fifo.UpdateCommand();
            }
        }

        private void Flip(ref RsxFifoCommand fifo)
        {
            uint bufferID = fifo.ReadNextParameter();

            if (CurrentState.FrameDirty)
            {
                // This is probably inaccurate
                Renderer.DrawFrame(1280, 720);
                CurrentState.FrameDirty = false;
            }

            if (!_cellGcmSys.FlipHandler.IsNullPtr)
            {
                PpuInterpreter.ExecuteFunction(_RSX_PPU_Thread, _cellGcmSys.FlipHandler, toc: true, [1, 0, 0, 0, 0]);
            }

            _memoryManager.Write<BigEndian<ulong>>(LabelsPtr + 0x10, 0);
            _memoryManager.Write<BigEndian<ulong>>(LabelsPtr + 0x10 + 0x8, 0);

            //Console.WriteLine($"[RSX] Flipped");

            LastFlipTime = Utility.ReadTime_Microseconds() * 8;
            Interlocked.Exchange<ulong>(ref _cellGcmSys.FlipStatus, 0);
        }

        private void Vblank()
        {
            if (!_cellGcmSys.VblankHandler.IsNullPtr)
            {
                PpuInterpreter.ExecuteFunction(_RSX_PPU_Thread, _cellGcmSys.VblankHandler, toc: true, [1, 0, 0, 0, 0]);
            }
        }

        private void SetRef(ref RsxFifoCommand fifo)
        {
            uint ref_value = fifo.ReadNextParameter();

            CellGcmCtrlRegister ctrl = _memoryManager.Read<CellGcmCtrlRegister>(CtrlPtr);
            ctrl.Ref = ref_value;
            _memoryManager.Write<CellGcmCtrlRegister>(CtrlPtr, ctrl);
        }

        private void SemaphoreBackendwriteOffset(ref RsxFifoCommand fifo)
        {
            CurrentState.CurrentSemaphoreOffset = fifo.ReadNextParameter();
            //Console.WriteLine($"[RSX] SemaphoreBackendwriteOffset = [{CurrentState.CurrentSemaphoreOffset}]");
        }

        private void SET_CTX_DMA_SEMAPHORE(ref RsxFifoCommand fifo)
        {
            CurrentState.CurrentSemaphoreLocation = fifo.ReadNextParameter() & 1;
        }

        private void SemaphoreBackendwriteRelease(ref RsxFifoCommand fifo)
        {
            // wvalue is: u32 wvalue = (value&0xff00ff00) | ((value>>16)&0xff) | ((value&0xff)<<16);
            // Reverse it
            uint wvalue = fifo.ReadNextParameter();
            uint value = (wvalue & 0xff00ff00) | ((wvalue & 0xff) << 16) | ((wvalue >> 16) & 0xff);
            _memoryManager.Write<BigEndian<uint>>(LabelsPtr + CurrentState.CurrentSemaphoreOffset, value);
            //Console.WriteLine($"[RSX] SemaphoreBackendwriteRelease [{CurrentState.CurrentSemaphoreOffset}] = 0x{value:X8}");
        }

        private void SemaphoreAcquire(ref RsxFifoCommand fifo)
        {
            BigEndian<uint> arg = fifo.ReadNextParameter();

            // This command makes RSX waits until semaphore value == argument
            // We just compare the values as big endian instead of reversing every time

            GuestPtr<BigEndian<uint>> ptr = LabelsPtr + CurrentState.CurrentSemaphoreOffset;

            //while (Volatile.Read(ref be_val) != arg.RawBE) {
            //    Thread.Yield();
            //}
        }

        private void SemaphoreRelease(ref RsxFifoCommand fifo)
        {
            uint value = fifo.ReadNextParameter();
            _memoryManager.Write<BigEndian<uint>>(LabelsPtr + CurrentState.CurrentSemaphoreOffset, value);
            //Console.WriteLine($"[RSX] SemaphoreRelease [{CurrentState.CurrentSemaphoreOffset}] = 0x{value:X8}");
        }

        internal void DividerFrequencyOp(ref RsxFifoCommand fifo)
        {
            uint op = fifo.ReadNextParameter();
            if (op != 0)
            {
                Console.WriteLine($"[RSX] NV40TCL_DIVIDER_FREQUENCY_OP = 0x{op:X8}");
            }
        }

        private void Primitive3DColorMask(ref RsxFifoCommand fifo)
        {
            uint colorMask = fifo.ReadNextParameter();

            bool a = (colorMask & 0xFF000000) != 0;
            bool r = (colorMask & 0x00FF0000) != 0;
            bool g = (colorMask & 0x0000FF00) != 0;
            bool b = (colorMask & 0x000000FF) != 0;

            Renderer.SetColorMask(r, g, b, a);
        }

        private void Primitive3DFogColor(ref RsxFifoCommand fifo)
        {
            uint fogColor = fifo.ReadNextParameter();
        }

        private void ViewPortHorizontal(ref RsxFifoCommand fifo)
        {
            uint w = fifo.ReadNextParameter() >> 16;
            uint h = fifo.ReadNextParameter() >> 16;
        }

        private void ViewPortVertical(ref RsxFifoCommand fifo)
        {
            uint p1 = fifo.ReadNextParameter();
            uint p2 = fifo.ReadNextParameter();
        }

        private void DepthRange(ref RsxFifoCommand fifo)
        {
            //TODO
            float min = Unsafe.BitCast<uint, float>(fifo.ReadNextParameter());
            float max = Unsafe.BitCast<uint, float>(fifo.ReadNextParameter());
        }

        private void ViewPortOffset(ref RsxFifoCommand fifo)
        {
            //TODO
            int index = (int)((fifo.CurrentCommand - NvCommand.Nv40TclViewportOffsetX) >> 2);
            uint raw = fifo.ReadNextParameter();
            float value = Unsafe.BitCast<uint, float>(raw);

            if (CurrentState.ViewPortOffset[index] != value)
            {
                Vector4 viewportOffset = CurrentState.ViewPortOffset;
                viewportOffset[index] = value;
                CurrentState.ViewPortOffset = viewportOffset;
                CurrentState.ViewPortOffsetDirty = true;
            }
        }

        private void ViewPortScale(ref RsxFifoCommand fifo)
        {
            //TODO
            int index = (int)((fifo.CurrentCommand - NvCommand.Nv40TclViewportScaleX) >> 2);
            uint raw = fifo.ReadNextParameter();
            float value = Unsafe.BitCast<uint, float>(raw);

            if (CurrentState.ViewPortScale[index] != value)
            {
                Vector4 viewporScale = CurrentState.ViewPortScale;
                viewporScale[index] = value;
                CurrentState.ViewPortScale = viewporScale;
                CurrentState.ViewPortScaleDirty = true;
            }
        }

        private void ScissorHorizontal(ref RsxFifoCommand fifo)
        {
            uint value = fifo.ReadNextParameter();
            CurrentState.ScissorX = value & 0xFFFF;
            CurrentState.ScissorWidth = (value >> 16) & 0xFFFF;
            Renderer.SetScissorHorizontal((int)CurrentState.ScissorX, (int)CurrentState.ScissorWidth);
        }

        private void ScissorVertical(ref RsxFifoCommand fifo)
        {
            uint value = fifo.ReadNextParameter();
            CurrentState.ScissorY = value & 0xFFFF;
            CurrentState.ScissorHeight = (value >> 16) & 0xFFFF;
            Renderer.SetScissorVertical(720 - (int)(CurrentState.ScissorY + CurrentState.ScissorHeight), (int)CurrentState.ScissorHeight);
        }

        private void DepthTestEnable(ref RsxFifoCommand fifo)
        {
            uint value = fifo.ReadNextParameter();
            CurrentState.DepthTestEnabled = value != 0;
            Renderer.SetDepthTest(CurrentState.DepthTestEnabled);
        }

        private void DepthFunction(ref RsxFifoCommand fifo)
        {
            // TODO: Enum
            uint function = fifo.ReadNextParameter();
            Renderer.SetDepthFunction(function);
        }

        private void ShadeModel(ref RsxFifoCommand fifo)
        {
            //TODO
            fifo.ClearFifo();
        }

        private void DepthWriteEnable(ref RsxFifoCommand fifo)
        {
            //Depth Mask
            uint value = fifo.ReadNextParameter();
            CurrentState.DepthMask = value > 0;
            Renderer.SetDepthMask(CurrentState.DepthMask);
        }

        private void FrontFace(ref RsxFifoCommand fifo)
        {
            //TODO
            fifo.ClearFifo();
        }

        private void Primitive_3D_DMA_In_Memory(ref RsxFifoCommand fifo)
        {
            //TODO
            fifo.ClearFifo();
        }

        private void DMAColor(ref RsxFifoCommand fifo)
        {
            if (fifo.CurrentCommand == NvCommand.Nv40TclDmaColor0)
            {
                CurrentState.SurfaceALocation = fifo.ReadNextParameter();
            }

            //TODO
            fifo.ClearFifo();
        }

        private void RTFormat(ref RsxFifoCommand fifo)
        {
            // TODO
            //Console.WriteLine($"RSX NV40TCL_RT_FORMAT");

            // format ?
            uint format = fifo.ReadNextParameter();

            // pitch ?
            uint pitch = fifo.ReadNextParameter();

            // Render surface coloroffset[0]
            CurrentState.SurfaceAOffset = fifo.ReadNextParameter();

            // other stuff
            fifo.ClearFifo();
        }

        private void ZetaPitch(ref RsxFifoCommand fifo)
        {
            //TODO
            fifo.ClearFifo();
        }

        private void Color2Pitch(ref RsxFifoCommand fifo)
        {
            //TODO
            fifo.ClearFifo();
        }

        private void Color3Pitch(ref RsxFifoCommand fifo)
        {
            //TODO
            fifo.ClearFifo();
        }

        private void RTEnable(ref RsxFifoCommand fifo)
        {
            //TODO
            fifo.ClearFifo();
        }

        private void WindowOffset(ref RsxFifoCommand fifo)
        {
            //TODO
            fifo.ClearFifo();
        }

        private void RTHorizontal(ref RsxFifoCommand fifo)
        {
            // Surface clip X
            uint clip = fifo.ReadNextParameter();
            uint x = clip & 0xFFFF;            // TODO
            int width = (int)((clip >> 16) & 0xFFFF);

            if (width != CurrentState.SurfaceClip[0])
            {
                Vector2 surfaceClip = CurrentState.SurfaceClip;
                surfaceClip[0] = width;
                CurrentState.SurfaceClip = surfaceClip;
                CurrentState.SurfaceClipDirty = true;
            }

            //Console.WriteLine($"[RSX] Surface Clip width = {width}");
        }

        private void RTVertical(ref RsxFifoCommand fifo)
        {
            // Surface clip Y
            uint clip = fifo.ReadNextParameter();
            uint y = clip & 0xFFFF;             // TODO
            int height = (int)((clip >> 16) & 0xFFFF);

            if (height != CurrentState.SurfaceClip[1])
            {
                Vector2 surfaceClip = CurrentState.SurfaceClip;
                surfaceClip[1] = height;
                CurrentState.SurfaceClip = surfaceClip;
                CurrentState.SurfaceClipDirty = true;
            }

            //Console.WriteLine($"[RSX] Surface Clip height = {height}");
        }

        private void ShaderWindow(ref RsxFifoCommand fifo)
        {
            //TODO
            fifo.ClearFifo();
        }

        private void ClearValueColor(ref RsxFifoCommand fifo)
        {
            uint color = fifo.ReadNextParameter();

            float r = (color & 0xFF) / 255.0f;
            float g = ((color >> 8) & 0xFF) / 255.0f;
            float b = ((color >> 16) & 0xFF) / 255.0f;
            float a = ((color >> 24) & 0xFF) / 255.0f;

            Renderer.SetClearColor(r, g, b, a);
        }

        private void ClearValueDepth(ref RsxFifoCommand fifo)
        {
            //Console.WriteLine($"RSX NV40TCL_CLEAR_VALUE_DEPTH param_count = {command.MethodCount}");
            fifo.ClearFifo();
        }

        private void ClearBuffers(ref RsxFifoCommand fifo)
        {
            //Console.WriteLine($"RSX NV40TCL_CLEAR_BUFFERS param_count = {command.MethodCount}");

            // ensure that we're clearing the target buffer
            BindSurfaceA();

            uint value = fifo.ReadNextParameter();
            if (((value >> 4) & 0xF) != 0)
            {           
                Renderer.ClearColorBuffer();
            }

            if (((value >> 1) & 1) != 0)
            {
                Renderer.ClearStencilBuffer();
            }

            if ((value & 1) != 0)
            {
                Renderer.SetDepthMask(true);
                Renderer.ClearDepthBuffer();
                Renderer.SetDepthMask(CurrentState.DepthMask);
            }

            CurrentState.FrameDirty = true;
        }

        private void DepthControl(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        private void ViewPortClipHorizontal(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        //-----------------------------------------------Shader stuff-------------------------------------------------
        private void VP_UploadFromID(ref RsxFifoCommand fifo)
        {
            uint loadIndex = fifo.ReadNextParameter() * 4; // Index of instruction to load at in the buffer
            _vertexShaderGenerator.VertexShaderLoadIndex = loadIndex;
        }

        private void VP_StartFromID(ref RsxFifoCommand fifo)
        {
            uint startIndex = fifo.ReadNextParameter() * 4; // Index of the first instruction in the program
            _vertexShaderGenerator.VertexShaderShaderStart = startIndex;
        }

        private void VP_UploadInstructions(ref RsxFifoCommand fifo)
        {
            //Console.WriteLine($"RSX NV40TCL_VP_UPLOAD_INST param_count = {param.Count}");
            _vertexShaderGenerator.UploadInstructions(fifo);
        }

        private void VP_AttributeEnable(ref RsxFifoCommand fifo)
        {
            uint mask = fifo.ReadNextParameter();
        }

        private void VP_ResultEnable(ref RsxFifoCommand fifo)
        {
            uint mask = fifo.ReadNextParameter();
        }

        private void TransformTimeout(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        private void VP_UploadConstantID(ref RsxFifoCommand fifo)
        {
            uint loadPosition = fifo.ReadNextParameter(); //Get load position (first arg)

            //Console.WriteLine($"RSX NV40TCL_VP_UPLOAD_CONST_ID param_count = {command.MethodCount} load at: {loadPosition}");
            //Console.WriteLine($"Expected count: {CurrentCommand.MethodCount}, actual params: {param.Count}");

            int index = (int)loadPosition * 4;

            while (!fifo.IsCompleted)
            {
                uint raw = fifo.ReadNextParameter();
                float value = Unsafe.BitCast<uint, float>(raw);

                if (value != CurrentState.Constants[index])
                {
                    CurrentState.Constants[index] = value;
                    CurrentState.ConstantsDirty = true;
                }

                index++;
            }
        }

        private void VP_UploadConstantX(ref RsxFifoCommand fifo)
        {
            //uint id = (CurrentCommand.Raw - NV40TCL_VP_UPLOAD_CONST_X) / 16;
            fifo.ClearFifo();

            // todo
            throw new Exception($"NV40TCL_VP_UPLOAD_CONST_X");
        }

        // Sends the address of the fragment shader program 
        private void FP_Address(ref RsxFifoCommand fifo)
        {
            uint offset_loc = fifo.ReadNextParameter();
            uint offset = offset_loc & ~3U;
            uint loc = (offset_loc & 3) - 1;

            uint address = OffsetToAddress(offset, loc);
            _fragmentShaderGenerator.FragmentShaderStartAddress = address;
        }

        private void FP_Control(ref RsxFifoCommand fifo)
        {
            uint fp_control = fifo.ReadNextParameter();
        }

        private void ClipPlaneEnable(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        private void TexCoordControl(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        private void SetContextDMAImageDest(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        private void SetOffsetDest(ref RsxFifoCommand fifo)
        {
            CurrentState.DestOffset = fifo.ReadNextParameter();
        }

        private void SetColorFormat(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        // Sets the position for NV308A_COLOR
        private void Point_Position(ref RsxFifoCommand fifo)
        {
            //Still needs to be figured out
            uint point = fifo.ReadNextParameter();
            CurrentState.PointX = point & 0xFFFF;
            CurrentState.PointY = point >> 16;
        }

        private void SizeOut(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        // Sends a fragment uniform at the positions set by NV308A_POINT
        private void Point_Color(ref RsxFifoCommand fifo)
        {
            //Still needs to be figured out

            uint address = OffsetToAddress((CurrentState.PointX << 2) + CurrentState.DestOffset, 0);

            Span<float> values = [0.0f, 0.0f, 0.0f, 0.0f];
            int index = 0;

            while (!fifo.IsCompleted)
            {
                if (index >= 4)
                {
                    throw new Exception("Point Color parameter >= 4");
                }

                // Reverse the swapF32_16 function
                uint raw = fifo.ReadNextParameter();
                raw = (raw >> 16) | (raw << 16);
                values[index++] = Unsafe.BitCast<uint, float>(raw);
            }

            // Save the address and value to be uploaded later
            Vector4 vector = new(values[0], values[1], values[2], values[3]);
            CurrentState.AllUniforms[address] = vector;
        }

        private void BlendEnable(ref RsxFifoCommand fifo)
        {
            bool isEnabled = fifo.ReadNextParameter() != 0;
            CurrentState.BlendingEnabled = isEnabled;
            Renderer.SetBlending(CurrentState.BlendingEnabled);
        }

        private void BlendFunctionSRC(ref RsxFifoCommand fifo)
        {
            uint value = fifo.ReadNextParameter();

            CurrentState.CurrentBlendSrcFactor = (RsxBlendFactor)(value & 0xFFFF);
            CurrentState.CurrentBlendSrcAlphaFactor = (RsxBlendFactor)(value >> 16);

            Renderer.SetBlendSrcFactors(CurrentState.CurrentBlendSrcFactor, CurrentState.CurrentBlendSrcAlphaFactor);
        }

        private void BlendFunctionDST(ref RsxFifoCommand fifo)
        {
            uint value = fifo.ReadNextParameter();

            CurrentState.CurrentBlendDestFactor = (RsxBlendFactor)(value & 0xFFFF);
            CurrentState.CurrentBlendDestAlphaFactor = (RsxBlendFactor)(value >> 16);

            Renderer.SetBlendDestFactors(CurrentState.CurrentBlendDestFactor, CurrentState.CurrentBlendDestAlphaFactor);
        }

        private void BlendColor(ref RsxFifoCommand fifo)
        {
            uint color = fifo.ReadNextParameter();

            float r = (color & 0xFF) / 255.0f;
            float g = ((color >> 8) & 0xFF) / 255.0f;
            float b = ((color >> 16) & 0xFF) / 255.0f;
            float a = ((color >> 24) & 0xFF) / 255.0f;

            Renderer.SetBlendColor(r, g, b, a);
        }

        private void BlendEquation(ref RsxFifoCommand fifo)
        {
            uint value = fifo.ReadNextParameter();
            RsxBlendEquation rgb = (RsxBlendEquation)(value & 0xFFFF);
            RsxBlendEquation alpha = (RsxBlendEquation)(value >> 16);

            Renderer.SetBlendEquation(rgb, alpha);
        }

        private void ColorLogicOPEnable(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        private void ColorLogicOP(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        // Sets texture offset
        private void TexOffset(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclTexOffset0) >> 5;
            uint offset = fifo.ReadNextParameter();

            CurrentState.Textures[location].Offset = offset;
            //Console.WriteLine($"RSX NV40TCL_TEX_OFFSET: tex[{location}] offset = 0x{offset:X8}");
        }

        private void TexFormat(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclTexFormat0) >> 5;
            uint format = fifo.ReadNextParameter();

            // Texture format contains a bunch of stuff
            uint memLocation = (format & 0x3) - 1;
            CurrentState.Textures[location].MemoryLocation = memLocation;
            CurrentState.Textures[location].Format = format;
        }

        private void TesSwizzle(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclTexSwizzle0) >> 5;
            uint swzzle = fifo.ReadNextParameter();
            CurrentState.Textures[location].SwizzleValue = swzzle;
        }

        private void TexSize0(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclTexSize00) >> 5;
            uint size = fifo.ReadNextParameter();
            uint height = size & 0xFFFF;
            uint width = (size >> 16) & 0xFFFF;
            CurrentState.Textures[location].Height = height;
            CurrentState.Textures[location].Width = width;
        }

        private void TexSize1(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclTexSize10) >> 2;
            uint pitch_depth = fifo.ReadNextParameter();
            uint pitch = pitch_depth & 0xFFFF;
            uint depth = (pitch_depth >> 20) & 0xFFF;
            CurrentState.Textures[location].Pitch = pitch;
            CurrentState.Textures[location].Depth = depth;
        }

        private void TexEnable(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclTexEnable0) >> 5;
            uint value = fifo.ReadNextParameter();
            bool isEnabled = (value >> 31) == 1;
            CurrentState.Textures[location].IsEnabled = isEnabled;
            // Console.WriteLine($"RSX NV40TCL_TEX_ENABLE {(isEnabled? "enabled" : "disabled")} tex: {location} address = 0x{CurrentState.TextureAttributes[location].Address:X8}");
        }


        private void TexFilter(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclTexFilter0) >> 5;
            uint filter = fifo.ReadNextParameter();
            CurrentState.Textures[location].Filter = filter;
        }

        private void TexWrap(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclTexWrap0) >> 5;
            uint wrap = fifo.ReadNextParameter();
            CurrentState.Textures[location].Wrap = wrap;
        }

        private void TexCacheCtl(ref RsxFifoCommand fifo)
        {
            fifo.ClearFifo();
        }

        private void VertexFormat(ref RsxFifoCommand fifo)
        {
            // Verex Buffer format
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclVtxfmt0) >> 2;

            uint format = fifo.ReadNextParameter();
            RsxVertexFormat type = (RsxVertexFormat)(format & 0xF);
            uint elements = (format >> 4) & 0xF;
            uint stride = (format >> 8) & 0xFF;
            uint frequency = (format >> 16) & 0xFFFFF;  // todo
            bool isNormalized = type == RsxVertexFormat.NormalizedSigned16 || type == RsxVertexFormat.NormalizedUnsigned8;

            CurrentState.VertexBuffers[location].AttribType = type;
            CurrentState.VertexBuffers[location].IsNormalized = isNormalized;
            CurrentState.VertexBuffers[location].NumberOfElements = elements;
            CurrentState.VertexBuffers[location].Stride = stride;
            CurrentState.VertexBuffers[location].IsEnabled = elements > 0;

            //Console.WriteLine($"RSX NV40TCL_VTXFMT type = {dtype} elements = {elements} stride = {stride} frequency = {frequency} isNormalized: {isNormalized} location = {location}");
        }

        private void VertexBufferAddress(ref RsxFifoCommand fifo)
        {   //Vertex Buffer Address
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclVtxbufAddress0) >> 2;
            uint offset = fifo.ReadNextParameter();
            uint isEA = offset >> 31;
            CurrentState.VertexBuffers[location].BufferAddress = OffsetToAddress(offset & 0x7FFFFFFF, isEA);

            //Console.WriteLine($"RSX NV40TCL_VTXBUF_ADDRESS location = {location} - offset = 0x{offset:X8} address = 0x{CurrentState.VertexAttributes[location].BufferAddress:X}");
        }

        private void VertexImmediate4F(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclVtxAttr4f0) >> 4;

            // Assuming that X, Y, Z, W are always provided. Othwerise we need to split this into 4 commands.
            float x = Unsafe.BitCast<uint, float>(fifo.ReadNextParameter());
            float y = Unsafe.BitCast<uint, float>(fifo.ReadNextParameter());
            float z = Unsafe.BitCast<uint, float>(fifo.ReadNextParameter());
            float w = Unsafe.BitCast<uint, float>(fifo.ReadNextParameter());

            //CurrentState.VertexBuffers[location].NumberOfElements = 4; // vec4
            //CurrentState.VertexBuffers[location].AttribType = RsxVertexFormatType.Float32;
            //CurrentState.VertexBuffers[location].IsNormalized = false;

            //CurrentState.VertexBuffers[location].ImmediateData.Add(x);
            //CurrentState.VertexBuffers[location].ImmediateData.Add(y);
            //CurrentState.VertexBuffers[location].ImmediateData.Add(z);
            //CurrentState.VertexBuffers[location].ImmediateData.Add(w);

            //Console.WriteLine($"vertex buffer {location} imm: ({x}. {y}, {z}, {w})");
        }

        private void VertexImmediate2F(ref RsxFifoCommand fifo)
        {
            int location = (fifo.CurrentCommand - NvCommand.Nv40TclVtxAttr2f0) >> 3;

            // Assuming that X, Y are always provided. Othwerise we need to split this into 2 commands.
            float x = Unsafe.BitCast<uint, float>(fifo.ReadNextParameter());
            float y = Unsafe.BitCast<uint, float>(fifo.ReadNextParameter());

            //CurrentState.VertexBuffers[location].NumberOfElements = 2; // vec2
            //CurrentState.VertexBuffers[location].AttribType = RsxVertexFormatType.Float32;       
            //CurrentState.VertexBuffers[location].IsNormalized = false;

            //CurrentState.VertexBuffers[location].ImmediateData.Add(x);
            //CurrentState.VertexBuffers[location].ImmediateData.Add(y);
        }

        private void IndexBatchOffset(ref RsxFifoCommand fifo)
        {
            uint offset = fifo.ReadNextParameter();
            uint loc_type = fifo.ReadNextParameter();

            uint loc = loc_type & 0xF;
            RsxIndexArrayType type = (RsxIndexArrayType)(loc_type >> 4);

            CurrentState.IndexArray.BufferAddress = OffsetToAddress(offset, loc);
            CurrentState.IndexArray.Type = type;

            //Console.WriteLine($"RSX NV40TCL_VB_INDEX_BATCH_OFFSET param_count = {command.MethodCount} offset = {offset:X} loc = {loc:X} type = {type:X} ");
        }

        private void BeginEnd(ref RsxFifoCommand fifo)
        {
            // TODO: figure out immediate mode

            uint mode = fifo.ReadNextParameter();
            CurrentState.Begin = mode != 0;
            CurrentState.BeginMode = (RsxPrimitive)mode;

            if (!CurrentState.Begin)
            {
                for (int location = 0; location < CurrentState.VertexBuffers.Length; location++)
                {
                    RsxVertexBuffer vertexBuffer = CurrentState.VertexBuffers[location];
                    vertexBuffer.ImmediateData.Clear();
                }
            }

            //Console.WriteLine($"[RSX] TODO NV40TCL_BEGIN_END Begin = {CurrentState.Begin} Mode = {CurrentState.BeginMode}");
        }

        private void IndexBatchDraw(ref RsxFifoCommand fifo)
        {
            // Draw indexed is mapped to GL DrawElements
            // Each param is a draw call

            CurrentState.IndexArray.Reset();

            while (!fifo.IsCompleted)
            {
                uint info = fifo.ReadNextParameter();
                uint startIndex = info & 0xFFFFFF;
                uint indicesCount = (info >> 24) + 1;
                CurrentState.IndexArray.AppendIndexArray(startIndex, indicesCount);
            }

            uint maxIndex = CurrentState.IndexArray.MaxElement;
            ReadOnlySpan<byte> indices = CurrentState.IndexArray.Data;

            // Set up vertex array and draw
            // we don't know the total vertices in the vertex buffer,
            // but we know that we need to read (maxIndex + 1) vertices
            uint vertexCount = maxIndex + 1;
            SetupRenderer(vertexCount);

            // Draw
            Renderer.IndexBatchDraw(CurrentState.BeginMode, CurrentState.IndexArray.ElementCount, CurrentState.IndexArray.Type, indices);
            CurrentState.FrameDirty = true;

            //Console.WriteLine($"RSX NV40TCL_VB_INDEX_BATCH_DRAW count = {indicesTotalCount}");
        }

        private void VertexBatchDraw(ref RsxFifoCommand fifo)
        {
            //Console.WriteLine($"[RSX] Draw arrays command count = {count}");
            RsxPrimitive mode = CurrentState.BeginMode;

            while (!fifo.IsCompleted)
            {
                uint drawCall = fifo.ReadNextParameter();
                uint start = drawCall & 0xFFFFFF;
                uint vertexCount = (drawCall >> 24) + 1;
                SetupRenderer(vertexCount, start);
                Renderer.VertexBatchDraw(mode, 0, (int)vertexCount);
            }

            CurrentState.FrameDirty = true;
        }
    }
}

