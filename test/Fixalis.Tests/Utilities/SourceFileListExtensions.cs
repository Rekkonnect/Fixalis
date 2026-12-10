// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis.Testing;

namespace Fixalis.Tests.Utilities;

public static class SourceFileListExtensions
{
    extension(SourceFileList list)
    {
        public void Add(TestSourceFile file)
        {
            list.Add((file.FileName, file.Source));
        }

        public void AddRange(IEnumerable<TestSourceFile> files)
        {
            foreach (var file in files)
            {
                list.Add(file);
            }
        }
    }
}

