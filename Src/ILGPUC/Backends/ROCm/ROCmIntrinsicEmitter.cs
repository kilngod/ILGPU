// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: ROCmIntrinsicEmitter.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------


// disable: max_line_length
using ILGPUC.IR;
using ILGPUC.IR.BasicBlockValues;
using ILGPUC.IR.PureValues;
using ILGPUC.IR.ModuleValues;
using System;
using System.Linq;

namespace ILGPUC.Backends.ROCm;

/// <summary>
/// Intrinsic emitter for AMD HIP (Heterogeneous-Compute Interface for Portability).
/// HIP is CUDA-compatible with minor keyword differences. Most intrinsics are identical to CUDA.
/// </summary>
sealed class ROCmIntrinsicEmitter(string architecture) : IntrinsicEmitter
{
    public override string EmitRocmWarpPrimitive(RocmWarpOperation operation,
        string resultType, string[] operandTypes, string[] operands)
    {
        if (architecture.Split(':')[0] != "gfx1201")
            throw new NotSupportedException("ROCm wave primitive requires gfx1201.");
        static string Slots(string value, int count) => string.Join(", ",
            Enumerable.Range(0, count).Select(i =>
                value + "." + StructureType.GetFieldName(i)));
        if (operation == RocmWarpOperation.LoadAcquireSystem)
            return $"__hip_atomic_load({operands[0]}, __ATOMIC_ACQUIRE, " +
                "__HIP_MEMORY_SCOPE_SYSTEM)";
        if (operation == RocmWarpOperation.StoreReleaseSystem)
            return $"__hip_atomic_store({operands[0]}, {operands[1]}, " +
                "__ATOMIC_RELEASE, __HIP_MEMORY_SCOPE_SYSTEM)";
        if (operation == RocmWarpOperation.LoadAcquireAgent)
            return $"__hip_atomic_load({operands[0]}, __ATOMIC_ACQUIRE, " +
                "__HIP_MEMORY_SCOPE_AGENT)";
        if (operation == RocmWarpOperation.StoreReleaseAgent)
            return $"__hip_atomic_store({operands[0]}, {operands[1]}, " +
                "__ATOMIC_RELEASE, __HIP_MEMORY_SCOPE_AGENT)";
        if (operation is RocmWarpOperation.PrefetchNamed or
            RocmWarpOperation.PrefetchTarget)
            return EmitNamedPrefetch(operation, operands);
        string? sparseFp8 = operation switch
        {
            RocmWarpOperation.SparseE4M3E4M3 => "fp8_fp8",
            RocmWarpOperation.SparseE4M3E5M2 => "fp8_bf8",
            RocmWarpOperation.SparseE5M2E4M3 => "bf8_fp8",
            RocmWarpOperation.SparseE5M2E5M2 => "bf8_bf8",
            _ => null,
        };
        if (sparseFp8 is not null)
            return $"([]({operandTypes[0]} a, {operandTypes[1]} b, " +
                $"{resultType} c, int m) {{ " +
                "using I2 = int [[clang::ext_vector_type(2)]]; " +
                "using I4 = int [[clang::ext_vector_type(4)]]; " +
                "using F8 = float [[clang::ext_vector_type(8)]]; " +
                $"I2 av{{{Slots("a", 2)}}}; I4 bv{{{Slots("b", 4)}}}; " +
                $"F8 cv{{{Slots("c", 8)}}}; " +
                $"F8 d = __builtin_amdgcn_swmmac_f32_16x16x32_{sparseFp8}_w32(" +
                "av, bv, cv, m); " +
                $"return {resultType}{{" + string.Join(", ",
                    Enumerable.Range(0, 8).Select(i => $"d[{i}]")) +
                $"}}; }})({string.Join(", ", operands)})";
        if (operation == RocmWarpOperation.SparseInt8)
            return $"([]({operandTypes[0]} a, {operandTypes[1]} b, " +
                $"{resultType} c, int m) {{ " +
                "using I2 = int [[clang::ext_vector_type(2)]]; " +
                "using I4 = int [[clang::ext_vector_type(4)]]; " +
                "using I8 = int [[clang::ext_vector_type(8)]]; " +
                "using B8 = signed char [[clang::ext_vector_type(8)]]; " +
                "using B16 = signed char [[clang::ext_vector_type(16)]]; " +
                $"I2 av{{{Slots("a", 2)}}}; I4 bv{{{Slots("b", 4)}}}; " +
                $"I8 cv{{{Slots("c", 8)}}}; " +
                "I8 d = __builtin_amdgcn_swmmac_i32_16x16x32_iu8_w32(" +
                "true, __builtin_bit_cast(B8, av), true, " +
                "__builtin_bit_cast(B16, bv), cv, m, false); " +
                $"return {resultType}{{" + string.Join(", ",
                    Enumerable.Range(0, 8).Select(i => $"d[{i}]")) +
                $"}}; }})({string.Join(", ", operands)})";
        if (operation == RocmWarpOperation.SparseInt4)
            return $"([](int a, {operandTypes[1]} b, {resultType} c, int m) {{ " +
                "using I2 = int [[clang::ext_vector_type(2)]]; " +
                "using I8 = int [[clang::ext_vector_type(8)]]; " +
                $"I2 bv{{{Slots("b", 2)}}}; I8 cv{{{Slots("c", 8)}}}; " +
                "I8 d = __builtin_amdgcn_swmmac_i32_16x16x32_iu4_w32(" +
                "true, a, true, bv, cv, m, false); " +
                $"return {resultType}{{" + string.Join(", ",
                    Enumerable.Range(0, 8).Select(i => $"d[{i}]")) +
                $"}}; }})({string.Join(", ", operands)})";
        if (operation == RocmWarpOperation.Dot4Int8)
            return $"__builtin_amdgcn_sudot4(true, {operands[0]}, " +
                $"true, {operands[1]}, {operands[2]}, false)";
        if (operation == RocmWarpOperation.DenseInt4)
            return $"([](int a, int b, {resultType} c) {{ " +
                "using I8 = int [[clang::ext_vector_type(8)]]; " +
                $"I8 cv{{{Slots("c", 8)}}}; " +
                "I8 d = __builtin_amdgcn_wmma_i32_16x16x16_iu4_w32_gfx12(" +
                "true, a, true, b, cv, false); " +
                $"return {resultType}{{" + string.Join(", ",
                    Enumerable.Range(0, 8).Select(i => $"d[{i}]")) +
                $"}}; }})({string.Join(", ", operands)})";
        if (operation == RocmWarpOperation.TransposeBytes)
            return "([](int* p) { using I2 = int [[clang::ext_vector_type(2)]]; " +
                "auto g = reinterpret_cast<__attribute__((address_space(1))) I2*>(" +
                "reinterpret_cast<uintptr_t>(p)); " +
                "I2 v = __builtin_amdgcn_global_load_tr_b64_v2i32(g); " +
                $"return {resultType}{{v[0], v[1]}}; }})({operands[0]})";
        if (operation == RocmWarpOperation.PrefetchNextLine)
            return "([]() { unsigned saved; asm volatile(\"" +
                ".p2align 7\\ns_getreg_b32 %0, hwreg(1, 24, 1)\\n\\t" +
                "s_setreg_imm32_b32 hwreg(1, 24, 1), 1\\n\\t" +
                ".Lck_site%=: s_prefetch_inst_pc_rel " +
                "108, null, 0\\n\\t" +
                ".p2align 7\\n.Lck_target%=:\\n.rept 32\\ns_nop 0\\n.endr\\n" +
                "s_setreg_b32 hwreg(1, 24, 1), %0\" : \"=&s\"(saved) : : \"memory\"); })()";
        if (operation is RocmWarpOperation.SparseFp16Acc16 or
            RocmWarpOperation.SparseBf16Acc16)
        {
            bool bf16 = operation == RocmWarpOperation.SparseBf16Acc16;
            string kind = bf16 ? "bf16" : "f16";
            string av16 = bf16 ? "av" : "__builtin_bit_cast(H8, av)";
            string bv16 = bf16 ? "bv" : "__builtin_bit_cast(H16, bv)";
            string cv16 = bf16 ? "cv" : "__builtin_bit_cast(H8, cv)";
            return $"([]({operandTypes[0]} a, {operandTypes[1]} b, " +
                $"{resultType} c, int m) {{ " +
                "using S8 = short [[clang::ext_vector_type(8)]]; " +
                "using S16 = short [[clang::ext_vector_type(16)]]; " +
                "using H8 = _Float16 [[clang::ext_vector_type(8)]]; " +
                "using H16 = _Float16 [[clang::ext_vector_type(16)]]; " +
                $"S8 av{{{Slots("a", 8)}}}; S16 bv{{{Slots("b", 16)}}}; " +
                $"S8 cv{{{Slots("c", 8)}}}; " +
                "S8 d = __builtin_bit_cast(S8, " +
                $"__builtin_amdgcn_swmmac_{kind}_16x16x32_{kind}_w32(" +
                $"{av16}, {bv16}, {cv16}, m)); " +
                $"return {resultType}{{" + string.Join(", ",
                    Enumerable.Range(0, 8).Select(i => $"d[{i}]")) +
                $"}}; }})({string.Join(", ", operands)})";
        }
        string suffix = operation == RocmWarpOperation.SparseBf16 ? "bf16" : "f16";
        string av = suffix == "bf16" ? "av" : "__builtin_bit_cast(H8, av)";
        string bv = suffix == "bf16" ? "bv" : "__builtin_bit_cast(H16, bv)";
        return $"([]({operandTypes[0]} a, {operandTypes[1]} b, " +
            $"{resultType} c, int metadata) {{ " +
            "using S8 = short [[clang::ext_vector_type(8)]]; " +
            "using S16 = short [[clang::ext_vector_type(16)]]; " +
            "using H8 = _Float16 [[clang::ext_vector_type(8)]]; " +
            "using H16 = _Float16 [[clang::ext_vector_type(16)]]; " +
            "using F8 = float [[clang::ext_vector_type(8)]]; " +
            $"S8 av{{{Slots("a", 8)}}}; S16 bv{{{Slots("b", 16)}}}; " +
            $"F8 cv{{{Slots("c", 8)}}}; " +
            $"F8 d = __builtin_amdgcn_swmmac_f32_16x16x32_{suffix}_w32(" +
            $"{av}, {bv}, cv, metadata); " +
            $"return {resultType}{{" + string.Join(", ",
                Enumerable.Range(0, 8).Select(i => $"d[{i}]")) +
            $"}}; }})({string.Join(", ", operands)})";
    }

    private static string EmitNamedPrefetch(RocmWarpOperation operation,
        string[] args)
    {
        static int Constant(string value, int min, int max)
        {
            if (!int.TryParse(value, out int result) || result < min || result > max)
                throw new NotSupportedException("Prefetch arguments must be bounded constants.");
            return result;
        }
        int id = Constant(args[0], 0, 1023);
        if (operation == RocmWarpOperation.PrefetchTarget)
            return "asm volatile(\".p2align 7\\n.local __ilgpu_pf_target_" + id +
                "\\n__ilgpu_pf_target_" + id + ":\" : : : \"memory\")";
        int lines = Constant(args[1], 1, 32);
        int offset = Constant(args[2], -128, 127);
        string direction = args[3] is "true" or "1" ? "b" :
            args[3] is "false" or "0" ? "f" :
            throw new NotSupportedException("Prefetch direction must be constant.");
        int site = Constant(args[4], 0, 1023);
        string label = $"__ilgpu_pf_site_{id}_{lines}_" +
            (offset < 0 ? "m" + -offset : offset.ToString()) + $"_{direction}_{site}";
        return "([]() { unsigned saved; asm volatile(\"" +
            "s_getreg_b32 %0, hwreg(1,24,1)\\n\\t" +
            "s_setreg_imm32_b32 hwreg(1,24,1), 1\\n.local " + label +
            "\\n" + label + ": s_prefetch_inst_pc_rel 0, null, " + (lines - 1) +
            "\\n\\ts_setreg_b32 hwreg(1,24,1), %0\" : \"=&s\"(saved) : : \"memory\"); })()";
    }

    public override string EmitWmmaF32Wave32(
        WmmaVariant variant,
        int inputSlots,
        string inputType,
        string accumulatorType,
        string a,
        string b,
        string accumulator)
    {
        string target = architecture.Split(':')[0].ToLowerInvariant();
        string builtin = (target, variant, inputSlots) switch
        {
            ("gfx1100", WmmaVariant.Bf16, 16) => "__builtin_amdgcn_wmma_f32_16x16x16_bf16_w32",
            ("gfx1201", WmmaVariant.Bf16, 8) => "__builtin_amdgcn_wmma_f32_16x16x16_bf16_w32_gfx12",
            ("gfx1201", WmmaVariant.E4M3FnE4M3Fn, 2) =>
                "__builtin_amdgcn_wmma_f32_16x16x16_fp8_fp8_w32_gfx12",
            ("gfx1201", WmmaVariant.E5M2E5M2, 2) =>
                "__builtin_amdgcn_wmma_f32_16x16x16_bf8_bf8_w32_gfx12",
            ("gfx1201", WmmaVariant.E4M3FnE5M2, 2) =>
                "__builtin_amdgcn_wmma_f32_16x16x16_fp8_bf8_w32_gfx12",
            ("gfx1201", WmmaVariant.E5M2E4M3Fn, 2) =>
                "__builtin_amdgcn_wmma_f32_16x16x16_bf8_fp8_w32_gfx12",
            _ => throw new NotSupportedException(
                $"{variant} WMMA has no {inputSlots}-slot wave32 lowering " +
                $"on ROCm target {architecture}."),
        };

        static string Slots(string fragment, int count) => string.Join(", ",
            Enumerable.Range(0, count).Select(i => $"{fragment}.{StructureType.GetFieldName(i)}"));

        string element = variant == WmmaVariant.Bf16 ? "short" : "int";
        var result = string.Join(", ", Enumerable.Range(0, 8).Select(i => $"d[{i}]"));
        return
            $"([]({inputType} a, {inputType} b, {accumulatorType} c) {{ " +
            $"using Operand = {element} [[clang::ext_vector_type({inputSlots})]]; " +
            "using Fp32 = float [[clang::ext_vector_type(8)]]; " +
            $"Operand av{{{Slots("a", inputSlots)}}}, bv{{{Slots("b", inputSlots)}}}; " +
            $"Fp32 cv{{{Slots("c", 8)}}}; " +
            $"Fp32 d = {builtin}(av, bv, cv); " +
            $"return {accumulatorType}{{{result}}}; }})({a}, {b}, {accumulator})";
    }


    #region Mathematical Operations

    /// <inheritdoc/>
    public override string EmitSin(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"sin({arg})" : $"sinf({arg})";

    /// <inheritdoc/>
    public override string EmitCos(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"cos({arg})" : $"cosf({arg})";

    /// <inheritdoc/>
    public override string EmitTan(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"tan({arg})" : $"tanf({arg})";

    /// <inheritdoc/>
    public override string EmitAsin(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"asin({arg})" : $"asinf({arg})";

    /// <inheritdoc/>
    public override string EmitAcos(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"acos({arg})" : $"acosf({arg})";

    /// <inheritdoc/>
    public override string EmitAtan(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"atan({arg})" : $"atanf({arg})";

    /// <inheritdoc/>
    public override string EmitAtan2(string y, string x, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"atan2({y}, {x})" : $"atan2f({y}, {x})";

    /// <inheritdoc/>
    public override string EmitSqrt(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"sqrt({arg})" : $"sqrtf({arg})";

    /// <inheritdoc/>
    public override string EmitRsqrt(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"rsqrt({arg})" : $"rsqrtf({arg})";

    /// <inheritdoc/>
    public override string EmitExp(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"exp({arg})" : $"expf({arg})";

    /// <inheritdoc/>
    public override string EmitExp2(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"exp2({arg})" : $"exp2f({arg})";

    /// <inheritdoc/>
    public override string EmitLog(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"log({arg})" : $"logf({arg})";

    /// <inheritdoc/>
    public override string EmitLog2(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"log2({arg})" : $"log2f({arg})";

    /// <inheritdoc/>
    public override string EmitLog10(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"log10({arg})" : $"log10f({arg})";

    /// <inheritdoc/>
    public override string EmitPow(string x, string y, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"pow({x}, {y})" : $"powf({x}, {y})";

    /// <inheritdoc/>
    public override string EmitPopCount(string arg, ArithmeticBasicValueType type) =>
        Is64BitInteger(type) ? $"__popcll({arg})" : $"__popc({arg})";

    /// <inheritdoc/>
    public override string EmitLeadingZeroCount(
        string arg,
        ArithmeticBasicValueType type) =>
        Is64BitInteger(type) ? $"__clzll({arg})" : $"__clz({arg})";

    /// <inheritdoc/>
    /// <remarks>
    /// There is no trailing-zero intrinsic; <c>__ffs</c> returns the 1-based
    /// position of the lowest set bit, or 0 for zero.
    /// </remarks>
    public override string EmitTrailingZeroCount(
        string arg,
        ArithmeticBasicValueType type) =>
        Is64BitInteger(type)
            ? $"({arg} == 0 ? 64 : __ffsll({arg}) - 1)"
            : $"({arg} == 0 ? 32 : __ffs({arg}) - 1)";

    /// <inheritdoc/>
    public override string EmitAbs(string arg, ArithmeticBasicValueType type) => type switch
    {
        ArithmeticBasicValueType.Float64 => $"fabs({arg})",
        ArithmeticBasicValueType.Float32 => $"fabsf({arg})",
        ArithmeticBasicValueType.Int64 => $"llabs({arg})",
        ArithmeticBasicValueType.UInt8 or ArithmeticBasicValueType.UInt16 or
        ArithmeticBasicValueType.UInt32 or ArithmeticBasicValueType.UInt64 => arg,
        _ => $"abs({arg})"
    };

    /// <inheritdoc/>
    public override string EmitMin(string arg1, string arg2, ArithmeticBasicValueType type) =>
        type switch
        {
            ArithmeticBasicValueType.Float64 => $"fmin({arg1}, {arg2})",
            ArithmeticBasicValueType.Float32 => $"fminf({arg1}, {arg2})",
            ArithmeticBasicValueType.Int64 or
            ArithmeticBasicValueType.UInt64 or
            ArithmeticBasicValueType.UInt32 => EmitSelect(arg1, "<", arg2),
            _ => $"min({arg1}, {arg2})"
        };

    /// <inheritdoc/>
    public override string EmitMax(string arg1, string arg2, ArithmeticBasicValueType type) =>
        type switch
        {
            ArithmeticBasicValueType.Float64 => $"fmax({arg1}, {arg2})",
            ArithmeticBasicValueType.Float32 => $"fmaxf({arg1}, {arg2})",
            ArithmeticBasicValueType.Int64 or
            ArithmeticBasicValueType.UInt64 or
            ArithmeticBasicValueType.UInt32 => EmitSelect(arg1, ">", arg2),
            _ => $"max({arg1}, {arg2})"
        };

    /// <summary>
    /// Emits a min/max as a conditional expression. HIP has no
    /// <c>llmin</c>/<c>ullmin</c>/<c>umin</c> helpers (those exist only in
    /// CUDA's headers), and its <c>min</c>/<c>max</c> overloads are not
    /// guaranteed for all 64-bit and unsigned types.
    /// </summary>
    private static string EmitSelect(string arg1, string comparison, string arg2) =>
        $"(({arg1}) {comparison} ({arg2}) ? ({arg1}) : ({arg2}))";

    /// <inheritdoc/>
    public override string EmitFloor(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"floor({arg})" : $"floorf({arg})";

    /// <inheritdoc/>
    public override string EmitCeil(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"ceil({arg})" : $"ceilf({arg})";

    /// <inheritdoc/>
    public override string EmitTrunc(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"trunc({arg})" : $"truncf({arg})";

    /// <inheritdoc/>
    public override string EmitRound(string arg, ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"round({arg})" : $"roundf({arg})";

    /// <inheritdoc/>
    public override string EmitClamp(
        string value,
        string min,
        string max,
        ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64
            ? $"fmin(fmax({value}, {min}), {max})"
            : $"fminf(fmaxf({value}, {min}), {max})";

    /// <inheritdoc/>
    public override string EmitMultiplyAdd(
        string a,
        string b,
        string c,
        ArithmeticBasicValueType type) =>
        type == ArithmeticBasicValueType.Float64 ? $"fma({a}, {b}, {c})" : $"fmaf({a}, {b}, {c})";

    #endregion

    #region Atomic Operations

    /// <inheritdoc/>
    public override string EmitAtomicAdd(
        string ptr,
        string value,
        ArithmeticBasicValueType type,
        MemoryAddressSpace addressSpace) => type switch
        {
            ArithmeticBasicValueType.Int32 => $"atomicAdd({ptr}, {value})",
            ArithmeticBasicValueType.Int64 => $"atomicAdd((unsigned long long*){ptr}, {value})",
            ArithmeticBasicValueType.Float32 => $"atomicAdd({ptr}, {value})",
            ArithmeticBasicValueType.Float64 => $"atomicAdd((double*){ptr}, {value})",
            _ => throw new NotSupportedException(
                $"Atomic add not supported for type {type} in HIP")
        };

    /// <inheritdoc/>
    public override string EmitAtomicExchange(
        string ptr,
        string value,
        ArithmeticBasicValueType type,
        MemoryAddressSpace addressSpace) =>
        type switch
        {
            ArithmeticBasicValueType.Int32 => $"atomicExch({ptr}, {value})",
            ArithmeticBasicValueType.Int64 => $"atomicExch((unsigned long long*){ptr}, {value})",
            ArithmeticBasicValueType.Float32 => $"atomicExch({ptr}, {value})",
            _ => throw new NotSupportedException(
                $"Atomic exchange not supported for type {type} in HIP")
        };

    /// <inheritdoc/>
    public override string EmitAtomicCAS(
        string ptr,
        string compare,
        string value,
        ArithmeticBasicValueType type,
        MemoryAddressSpace addressSpace) =>
        type switch
        {
            ArithmeticBasicValueType.Int32 or ArithmeticBasicValueType.UInt32 =>
                $"atomicCAS({ptr}, {compare}, {value})",
            ArithmeticBasicValueType.Int64 or ArithmeticBasicValueType.UInt64 =>
                $"atomicCAS((unsigned long long*){ptr}, {compare}, {value})",
            _ => throw new NotSupportedException(
                $"Atomic CAS not supported for type {type} in HIP")
        };

    /// <inheritdoc/>
    public override string EmitAtomicMin(
        string ptr,
        string value,
        ArithmeticBasicValueType type,
        MemoryAddressSpace addressSpace) =>
        type switch
        {
            ArithmeticBasicValueType.Int32 => $"atomicMin({ptr}, {value})",
            ArithmeticBasicValueType.Int64 => $"atomicMin((long long*){ptr}, {value})",
            _ => throw new NotSupportedException(
                $"Atomic min not supported for type {type} in HIP")
        };

    /// <inheritdoc/>
    public override string EmitAtomicMax(
        string ptr,
        string value,
        ArithmeticBasicValueType type,
        MemoryAddressSpace addressSpace) =>
        type switch
        {
            ArithmeticBasicValueType.Int32 => $"atomicMax({ptr}, {value})",
            ArithmeticBasicValueType.Int64 => $"atomicMax((long long*){ptr}, {value})",
            _ => throw new NotSupportedException(
                $"Atomic max not supported for type {type} in HIP")
        };

    /// <inheritdoc/>
    public override string EmitAtomicAnd(
        string ptr,
        string value,
        ArithmeticBasicValueType type,
        MemoryAddressSpace addressSpace) =>
        type switch
        {
            ArithmeticBasicValueType.Int32 => $"atomicAnd({ptr}, {value})",
            ArithmeticBasicValueType.Int64 => $"atomicAnd((unsigned long long*){ptr}, {value})",
            _ => throw new NotSupportedException(
                $"Atomic AND not supported for type {type} in HIP")
        };

    /// <inheritdoc/>
    public override string EmitAtomicOr(
        string ptr,
        string value,
        ArithmeticBasicValueType type,
        MemoryAddressSpace addressSpace) =>
        type switch
        {
            ArithmeticBasicValueType.Int32 => $"atomicOr({ptr}, {value})",
            ArithmeticBasicValueType.Int64 => $"atomicOr((unsigned long long*){ptr}, {value})",
            _ => throw new NotSupportedException(
                $"Atomic OR not supported for type {type} in HIP")
        };

    /// <inheritdoc/>
    public override string EmitAtomicXor(
        string ptr,
        string value,
        ArithmeticBasicValueType type,
        MemoryAddressSpace addressSpace) =>
        type switch
        {
            ArithmeticBasicValueType.Int32 => $"atomicXor({ptr}, {value})",
            ArithmeticBasicValueType.Int64 => $"atomicXor((unsigned long long*){ptr}, {value})",
            _ => throw new NotSupportedException(
                $"Atomic XOR not supported for type {type} in HIP")
        };

    #endregion

    #region Bit-Reinterpret Casts

    // HIP exposes the same bit-cast intrinsics as CUDA.

    /// <inheritdoc/>
    public override string EmitFloatAsInt(
        string arg,
        BasicValueType sourceType,
        BasicValueType targetType) =>
        sourceType switch
        {
            BasicValueType.Float32 => $"__float_as_int({arg})",
            BasicValueType.Float64 => $"__double_as_longlong({arg})",
            _ => throw new NotSupportedException(
                $"Float-as-int reinterpret not supported for source {sourceType}")
        };

    /// <inheritdoc/>
    public override string EmitIntAsFloat(
        string arg,
        BasicValueType sourceType,
        BasicValueType targetType) =>
        targetType switch
        {
            BasicValueType.Float32 => $"__int_as_float({arg})",
            BasicValueType.Float64 => $"__longlong_as_double({arg})",
            _ => throw new NotSupportedException(
                $"Int-as-float reinterpret not supported for target {targetType}")
        };

    #endregion

    #region Synchronization

    // HIP synchronization is identical to CUDA
    /// <inheritdoc/>
    public override string EmitBarrier() => "__syncthreads()";

    /// <inheritdoc/>
    public override string? EmitPredicateBarrier(
        string predicate,
        PredicateBarrierKind kind,
        PredicateBarrierPredicateKind predicateKind)
    {
        if (kind != PredicateBarrierKind.GroupLevel)
            return null;

        var intrinsic = predicateKind switch
        {
            PredicateBarrierPredicateKind.PopCount => "__syncthreads_count",
            PredicateBarrierPredicateKind.And => "__syncthreads_and",
            PredicateBarrierPredicateKind.Or => "__syncthreads_or",
            _ => throw new ArgumentOutOfRangeException(nameof(predicateKind)),
        };
        return $"{intrinsic}({predicate})";
    }

    /// <inheritdoc/>
    public override string EmitMemoryFence() => "__threadfence()";

    /// <inheritdoc/>
    public override string EmitMemoryFence(MemoryBarrierKind kind) => kind switch
    {
        MemoryBarrierKind.GroupLevel => "__threadfence_block()",
        MemoryBarrierKind.DeviceLevel => "__threadfence()",
        MemoryBarrierKind.SystemLevel => "__threadfence_system()",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    #endregion

    #region Warp/Wave Primitives

    /// <inheritdoc/>
    public override string EmitShuffle(
        string variable,
        string origin,
        ShuffleKind kind,
        ArithmeticBasicValueType type)
    {
        // HIP uses __shfl variants (without _sync suffix)
        var intrinsic = kind switch
        {
            ShuffleKind.Generic => "__shfl",
            ShuffleKind.Down => "__shfl_down",
            ShuffleKind.Up => "__shfl_up",
            ShuffleKind.Xor => "__shfl_xor",
            _ => throw new ArgumentException($"Unknown shuffle kind: {kind}")
        };

        return $"{intrinsic}({variable}, {origin})";
    }

    /// <inheritdoc/>
    public override string EmitBroadcast(
        string variable,
        string origin,
        BroadcastKind kind,
        ArithmeticBasicValueType type)
    {
        // Broadcast is shuffle with all threads reading from the same source
        if (kind == BroadcastKind.WarpLevel)
            return $"__shfl({variable}, {origin})";

        // Group-level broadcast not directly supported
        throw new NotSupportedException(
            "Group-level broadcast requires shared memory and is not supported as a "
            + "direct intrinsic.");
    }

    /// <inheritdoc/>
    public override string EmitWarpReduce(
        string variable,
        BinaryArithmeticKind operation,
        WarpReduceKind kind,
        ArithmeticBasicValueType type) =>
        throw new NotSupportedException(
            "Warp reduce/scan must be lowered to shuffles before codegen");

    /// <inheritdoc/>
    public override string EmitWarpScan(
        string variable,
        BinaryArithmeticKind operation,
        WarpScanKind kind,
        ArithmeticBasicValueType type) =>
        throw new NotSupportedException(
            "Warp reduce/scan must be lowered to shuffles before codegen");

    #endregion

    #region Thread/Block Identification

    // HIP uses hipThreadIdx_x, hipBlockIdx_x, etc. instead of CUDA's threadIdx.x
    /// <inheritdoc/>
    public override string EmitLaneIdx(int dimension) =>
        dimension == 0 ? "(__lane_id() % warpSize)" : "0";

    /// <inheritdoc/>
    public override string EmitWarpIdx(int dimension) =>
        dimension == 0 ? "(hipThreadIdx_x / warpSize)" : "0";

    /// <inheritdoc/>
    public override string EmitWarpDim(int dimension) =>
        dimension == 0 ? "warpSize" : "1";

    /// <inheritdoc/>
    public override string EmitThreadIdx(int dimension) =>
        $"hipThreadIdx_{GetDimensionChar(dimension)}";

    /// <inheritdoc/>
    public override string EmitBlockIdx(int dimension) =>
        $"hipBlockIdx_{GetDimensionChar(dimension)}";

    /// <inheritdoc/>
    public override string EmitBlockDim(int dimension) =>
        $"hipBlockDim_{GetDimensionChar(dimension)}";

    /// <inheritdoc/>
    public override string EmitGridDim(int dimension) =>
        $"hipGridDim_{GetDimensionChar(dimension)}";

    private static char GetDimensionChar(int dimension) => dimension switch
    {
        0 => 'x',
        1 => 'y',
        2 => 'z',
        _ => throw new ArgumentOutOfRangeException(nameof(dimension))
    };

    #endregion

    #region Debug and Utility

    /// <inheritdoc/>
    public override string EmitPrintf(string format, params string[] args)
    {
        var argList = args.Length > 0 ? ", " + string.Join(", ", args) : "";
        return $"printf(\"{format}\"{argList})";
    }

    /// <inheritdoc/>
    public override string EmitAssert(string condition, string? message = null)
    {
        // HIP supports native assert (same as CUDA)
        return $"assert({condition})";
    }

    /// <inheritdoc/>
    public override bool SupportsPrintf => true;

    /// <inheritdoc/>
    public override bool SupportsAssert => true;

    #endregion

    #region Constant Emission

    /// <inheritdoc/>
    public override string EmitHalfConstant(ushort rawBits) =>
        $"__ushort_as_half(0x{rawBits:X4})";

    #endregion
}
