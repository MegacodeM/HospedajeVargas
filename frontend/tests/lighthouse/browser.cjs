const { chromium } = require('@playwright/test');
const { mkdtemp, readFile, rm } = require('node:fs/promises');
const { tmpdir } = require('node:os');
const { join } = require('node:path');

// Lighthouse attaches to the same Chromium distribution used by the E2E suite.
exports.launch = async function launch() {
  const profile = await mkdtemp(join(tmpdir(), 'hv-lighthouse-'));
  let context;
  async function close() {
    try { await context?.close(); }
    finally { await rm(profile, { recursive: true, force: true }); }
  }
  try {
    context = await chromium.launchPersistentContext(profile, {
      executablePath: chromium.executablePath(),
      args: ['--remote-debugging-address=127.0.0.1', '--remote-debugging-port=0'],
    });
    const endpoint = await readFile(join(profile, 'DevToolsActivePort'), 'utf8');
    const port = Number(endpoint.split(/\r?\n/)[0]);
    if (!Number.isInteger(port) || port <= 0 || port > 65535) throw Error('Invalid Chromium debugging port');
    return { port, close };
  } catch (error) {
    await close();
    throw error;
  }
};
