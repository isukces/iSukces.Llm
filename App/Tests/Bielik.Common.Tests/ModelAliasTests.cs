using System;
using System.Collections.Generic;
using System.IO;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy aliasów modeli - typu domenowego, mapowań, rejestru oraz magazynu
///     mapowań zapisywanych osobno dla każdego hosta.
/// </summary>
public class ModelAliasTests
{
    [Fact]
    public void T01_Alias_Should_Reject_Invalid_Characters()
    {
        Assert.Throws<ArgumentException>(() => new LlmModelAlias("zły alias"));
        Assert.Throws<ArgumentException>(() => new LlmModelAlias(new string('a', 65)));
    }

    [Fact]
    public void T02_Mapping_Should_Match_Model_By_Exact_Name()
    {
        var mapping = CreateMapping(LlmModelAliasMatchKind.Exact, ["gpt-4o-mini"]);

        Assert.True(mapping.Matches("gpt-4o-mini"));
        Assert.False(mapping.Matches("gpt-4o"));
    }

    [Fact]
    public void T03_Mapping_Should_Match_Model_By_Prefix()
    {
        var mapping = CreateMapping(LlmModelAliasMatchKind.Prefix, ["gpt-4o"]);

        Assert.True(mapping.Matches("gpt-4o-mini"));
        Assert.False(mapping.Matches("gpt-4.1"));
    }

    [Fact]
    public void T04_Mapping_Should_Match_Model_From_List()
    {
        var mapping = CreateMapping(LlmModelAliasMatchKind.List, ["gpt-4o-mini", "gpt-4o"]);

        Assert.True(mapping.Matches("gpt-4o"));
        Assert.False(mapping.Matches("gpt-4.1"));
    }

    [Fact]
    public void T05_Registry_Should_Resolve_Alias_Against_Available_Models()
    {
        var registry = new LlmModelAliasRegistry([CreateMapping(LlmModelAliasMatchKind.Prefix, ["gpt-4o"])]);

        var resolved = registry.Resolve(new LlmModelAlias("default-chat"), ["gpt-4o-mini", "gpt-4.1"]);

        Assert.NotNull(resolved);
        Assert.Equal("gpt-4o-mini", resolved!.Value.Value);
    }

    [Fact]
    public void T06_Registry_Should_Not_Resolve_Alias_When_No_Model_Matches()
    {
        var registry = new LlmModelAliasRegistry([CreateMapping(LlmModelAliasMatchKind.Exact, ["gpt-4o-mini"])]);

        var resolved = registry.Resolve(new LlmModelAlias("default-chat"), ["gpt-4.1"]);

        Assert.Null(resolved);
    }

    [Fact]
    public void T07_Registry_Should_Find_Alias_For_Model_Name()
    {
        var registry = new LlmModelAliasRegistry([CreateMapping(LlmModelAliasMatchKind.Prefix, ["gpt-4o"])]);

        var alias = registry.FindAliasForModel("gpt-4o-mini");

        Assert.NotNull(alias);
        Assert.Equal("default-chat", alias!.Value.Value);
    }

    [Fact]
    public void T08_Registry_Should_Replace_Mapping_With_Same_Alias()
    {
        var registry = new LlmModelAliasRegistry([CreateMapping(LlmModelAliasMatchKind.Exact, ["gpt-4o-mini"])]);

        var updated = registry.With(CreateMapping(LlmModelAliasMatchKind.Exact, ["gpt-4.1"]));

        Assert.Single(updated.Mappings);
        Assert.True(updated.Find(new LlmModelAlias("default-chat"))!.Matches("gpt-4.1"));
    }

    [Fact]
    public void T09_Store_Should_Save_And_Load_Mappings_For_Host()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmModelAliasStore(root);
            var registry = new LlmModelAliasRegistry([CreateMapping(LlmModelAliasMatchKind.Exact, ["gpt-4o-mini"])]);

            var path = store.Save(LlmHostKind.OpenAi, registry);

            Assert.True(File.Exists(path));
            var loaded = store.Load(LlmHostKind.OpenAi);
            Assert.Single(loaded.Mappings);
            Assert.Equal("default-chat", loaded.Mappings[0].Alias.Value);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T10_Store_Should_Return_Empty_Registry_When_File_Is_Missing()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmModelAliasStore(root);

            var loaded = store.Load(LlmHostKind.Ollama);

            Assert.Empty(loaded.Mappings);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T11_Store_Should_Keep_Mappings_Separate_Per_Host()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmModelAliasStore(root);
            var registry = new LlmModelAliasRegistry([CreateMapping(LlmModelAliasMatchKind.Exact, ["gpt-4o-mini"])]);

            store.Save(LlmHostKind.OpenAi, registry);

            Assert.Empty(store.Load(LlmHostKind.Ollama).Mappings);
            Assert.Single(store.Load(LlmHostKind.OpenAi).Mappings);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T12_Metadata_Should_Keep_Model_Alias()
    {
        var metadata = new LlmRecordingMetadata(
            DateTimeOffset.Now,
            LlmHostKind.OpenAi,
            LlmProtocolVariant.OpenAiCompatible,
            "2026-12",
            new LlmModelId("gpt-4o-mini"),
            new LlmScenarioId("chat-basic"),
            LlmRecordingOrigin.RealSystem,
            new LlmModelAlias("default-chat"));

        Assert.NotNull(metadata.ModelAlias);
        Assert.Equal("default-chat", metadata.ModelAlias!.Value.Value);
    }

    private static LlmModelAliasMapping CreateMapping(LlmModelAliasMatchKind kind, string[] acceptedValues)
    {
        return new LlmModelAliasMapping(
            new LlmModelAlias("default-chat"),
            kind,
            acceptedValues);
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "llm-aliases-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
    }
}
