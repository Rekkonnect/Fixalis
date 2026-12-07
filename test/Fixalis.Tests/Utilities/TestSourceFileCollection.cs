// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Garyon.Extensions;

namespace Fixalis.Tests.Utilities;

public sealed class TestSourceFileCollection(IReadOnlyList<TestSourceFile> files)
{
    private IReadOnlyList<TestSourceFile>? _uniqueFiles;

    public IReadOnlyList<TestSourceFile> GetUniqueFiles()
    {
        return _uniqueFiles ??= CalculateUniqueFiles();
    }

    private IReadOnlyList<TestSourceFile> CalculateUniqueFiles()
    {
        var dictionary = files.GroupBy(s => s.FileName)
            .ToDictionary(s => s.Key, s => s.ToList());

        var resultingFiles = new List<TestSourceFile>(files.Count);
        foreach (var (name, files) in dictionary)
        {
            if (files is [var singleFile])
            {
                resultingFiles.Add(singleFile);
                continue;
            }

            foreach (var (index, file) in files.Index())
            {
                var renamed = file with
                {
                    FileName = AppendIndexToFileName(file.FileName, index),
                };
                resultingFiles.Add(renamed);
            }
        }

        return resultingFiles;
    }

    private static string AppendIndexToFileName(string fileName, int index)
    {
        var extensionlessName = Path.GetFileNameWithoutExtension(fileName);
        var fileInfo = new FileInfo(fileName);
        var renamed = fileInfo.RenameWithoutExtension($"{extensionlessName}.{index}");
        return renamed.FullName;
    }
}

