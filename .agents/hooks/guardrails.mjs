#!/usr/bin/env node
// PreToolUse guardrails. Reads the hook JSON on stdin.
// Prints a permissionDecision (ask/deny) or nothing. Nothing = normal permission flow.
// Fails open: any parse or internal error exits 0 with no output.
import { readFileSync } from 'node:fs';
import os from 'node:os';
import path from 'node:path';

const PROTECTED = new Set(['global.json', 'nuget.config']);
const EDIT_TOOLS = new Set(['Edit', 'Write', 'MultiEdit', 'NotebookEdit']);
const WRAPPERS = new Set(['sudo', 'command', 'env', 'time', 'nohup', 'exec', 'builtin', 'nice']);
const WRITERS = new Set(['tee', 'mv', 'cp', 'rm', 'truncate', 'dd', 'install']);

const ask = (reason) => ({ decision: 'ask', reason });
const deny = (reason) => ({ decision: 'deny', reason });
const isProtected = (p) => typeof p === 'string' && PROTECTED.has(path.basename(p).toLowerCase());

// Split a shell command into segments of tokens. Handles quotes and ; | & ( ) newline.
// shortcut: no `cd` tracking, heredocs or $(...) evaluation; upgrade if bypasses matter.
function parse(cmd) {
  const segments = [];
  let tokens = [], cur = '', has = false, quote = null;
  const endTok = () => { if (has) tokens.push(cur); cur = ''; has = false; };
  const endSeg = () => { endTok(); if (tokens.length) segments.push(tokens); tokens = []; };
  for (let i = 0; i < cmd.length; i++) {
    const c = cmd[i];
    if (quote) {
      if (c === quote) quote = null;
      else if (c === '\\' && quote === '"' && i + 1 < cmd.length) cur += cmd[++i];
      else cur += c;
    } else if (c === "'" || c === '"') { quote = c; has = true; }
    else if (c === '\\' && i + 1 < cmd.length) { cur += cmd[++i]; has = true; }
    else if (';|&()`\n'.includes(c)) endSeg();
    else if (/\s/.test(c)) endTok();
    else { cur += c; has = true; }
  }
  endSeg();
  return segments;
}

// Drop env assignments and wrappers such as sudo, return [command, ...args].
function commandOf(tokens) {
  const t = [...tokens];
  while (t.length && (/^[A-Za-z_]\w*=/.test(t[0]) || WRAPPERS.has(t[0]))) t.shift();
  return t.length ? [path.basename(t[0]), ...t.slice(1)] : [];
}

const positional = (args) => args.filter((a) => !a.startsWith('-'));

function rmTargets(args) {
  const targets = [];
  let recursive = false, force = false, endOpts = false;
  for (const a of args) {
    if (!endOpts && a === '--') { endOpts = true; continue; }
    if (!endOpts && a.startsWith('--')) {
      if (a === '--recursive') recursive = true;
      if (a === '--force') force = true;
    } else if (!endOpts && a.startsWith('-')) {
      if (/[rR]/.test(a)) recursive = true;
      if (a.includes('f')) force = true;
    } else targets.push(a);
  }
  return recursive && force ? targets : null;
}

function check(input) {
  const tool = input.tool_name;
  const ti = input.tool_input ?? {};
  const root = path.resolve(process.env.CLAUDE_PROJECT_DIR || input.cwd || process.cwd());
  const cwd = path.resolve(input.cwd || root);
  const found = [];

  if (EDIT_TOOLS.has(tool) && (isProtected(ti.file_path) || isProtected(ti.notebook_path))) {
    found.push(ask(`Editing ${path.basename(ti.file_path ?? ti.notebook_path)} needs your approval.`));
  }

  if (tool === 'Bash' && typeof ti.command === 'string') {
    const raw = ti.command;
    if (/>>?\s*\S*(global\.json|nuget\.config)/i.test(raw)) {
      found.push(ask('Command redirects output into global.json or NuGet.config.'));
    }
    for (const seg of parse(raw)) {
      const [cmd, ...args] = commandOf(seg);
      if (!cmd) continue;

      const writes = WRITERS.has(cmd) || (['sed', 'perl'].includes(cmd) && args.some((a) => /^-\w*i/.test(a)));
      if (writes && args.some(isProtected)) {
        found.push(ask(`\`${cmd}\` would modify global.json or NuGet.config.`));
      }

      const pos = positional(args);
      if (cmd === 'mise' && ['run', 'r'].includes(pos[0]) && pos[1] === 'run') {
        found.push(ask('`mise run run` starts the Aspire AppHost. AGENTS.md: only when the user asks.'));
      }
      if (cmd === 'aspire' && pos[0] === 'start') {
        found.push(ask('`aspire start` starts the AppHost. AGENTS.md: only when the user asks.'));
      }

      if (cmd === 'git' && pos.includes('push')) {
        const after = args.slice(args.indexOf('push') + 1);
        if (after.some((a) => a === '--force' || /^-(?!-)\w*f/.test(a))) {
          found.push(deny('`git push --force` is blocked. Use --force-with-lease if you really need it.'));
        }
      }

      if (cmd === 'rm') {
        const targets = rmTargets(args);
        for (const t of targets ?? []) {
          if (/[$`]/.test(t)) { found.push(ask(`rm -rf target "${t}" cannot be resolved statically.`)); continue; }
          const expanded = t === '~' || t.startsWith('~/') ? path.join(os.homedir(), t.slice(1)) : t;
          const abs = path.resolve(cwd, expanded);
          if (abs !== root && !abs.startsWith(root + path.sep)) {
            found.push(deny(`rm -rf outside the repo is blocked: ${abs}`));
          }
        }
      }
    }
  }

  return found.find((f) => f.decision === 'deny') ?? found[0] ?? null;
}

try {
  const input = JSON.parse(readFileSync(0, 'utf8'));
  const result = check(input);
  if (result) {
    process.stdout.write(JSON.stringify({
      hookSpecificOutput: {
        hookEventName: 'PreToolUse',
        permissionDecision: result.decision,
        permissionDecisionReason: result.reason,
      },
    }));
  }
} catch {
  // Parse or internal error: allow.
}
process.exit(0);
