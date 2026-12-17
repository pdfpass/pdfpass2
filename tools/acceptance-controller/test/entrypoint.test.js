import test from "node:test";
import assert from "node:assert/strict";
import { execFileSync, spawnSync } from "node:child_process";
import { cpSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { encodeRecord } from "../lib/evidence.js";
import { fixture } from "./fixtures.js";

test("real entrypoint from tracked sources: earlier policy pin survives configuration and product commits only", () => {
  const work = mkdtempSync(join(tmpdir(), "pdfpass2-policy-"));
  try {
    const dir = join(work, "tools", "acceptance-controller");
    mkdirSync(dir, { recursive: true });
    mkdirSync(join(work, "docs"));
    for (const part of ["dispatch.js", "lib", "package.json"])
      cpSync(fileURLToPath(new URL(`../${part}`, import.meta.url)), join(dir, part), { recursive: true });
    const git = (...args) =>
      execFileSync(
        "git",
        [
          "-c",
          "user.name=Fixture",
          "-c",
          "user.email=fixture@example.invalid",
          "-c",
          "commit.gpgsign=false",
          "-c",
          "core.hooksPath=nonexistent",
          ...args,
        ],
        { cwd: work, encoding: "utf8", stdio: ["ignore", "pipe", "pipe"] },
      ).trim();
    const commit = (message) => {
      git("add", ".");
      git("commit", "-qm", message);
      return git("rev-parse", "HEAD");
    };
    git("init", "-qb", "main");
    const pin = commit("immutable policy");
    const { g, c } = fixture();
    g.issuedAt = "2020-01-01T00:00:00Z";
    g.expiresAt = "2099-01-01T00:00:00Z";
    g.policySha = c.policySha = pin;
    writeFileSync(join(dir, "config.json"), JSON.stringify(c));
    writeFileSync(join(work, "docs/kilo-batch-authorization.md"), encodeRecord(g));
    const invoke = (revision) =>
      spawnSync(process.execPath, [join(dir, "dispatch.js"), "--preflight"], {
        cwd: work,
        encoding: "utf8",
        env: {
          PATH: process.env.PATH,
          SystemRoot: process.env.SystemRoot || "",
          GITHUB_REPOSITORY: c.repository,
          GITHUB_REF: "refs/heads/main",
          GITHUB_SHA: revision,
          PDFPASS2_ACCEPTANCE_RULESET_PINS: JSON.stringify(c.rulesets),
        },
      });
    let result = invoke(commit("configuration"));
    assert.equal(result.status, 0, result.stderr);
    writeFileSync(join(work, "product.txt"), "harmless");
    result = invoke(commit("product"));
    assert.equal(result.status, 0, result.stderr);
    writeFileSync(join(work, "AGENTS.md"), "changed policy");
    assert.equal(invoke(commit("policy drift")).status, 1);
  } finally {
    rmSync(work, { recursive: true, force: true });
  }
});
