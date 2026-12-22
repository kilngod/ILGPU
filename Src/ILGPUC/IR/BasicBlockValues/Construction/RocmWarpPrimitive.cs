// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: RocmWarpPrimitive.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPUC.IR.ModuleValues;

namespace ILGPUC.IR.BasicBlockValues.Construction;

partial class BasicBlockBuilder
{
    public Value CreateRocmWarpPrimitive(Location location, TypeValue type,
        RocmWarpOperation operation, ref ValueBuilderList operands) =>
        Append(new RocmWarpPrimitive(GetInitializer(location), type,
            operation, ref operands));
}
