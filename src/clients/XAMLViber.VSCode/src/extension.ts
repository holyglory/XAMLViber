// Entry point for the XAMLViber VS Code extension.
// Thin client: discovers the daemon, connects to the MCP facade, and registers UI contributions.

import * as vscode from "vscode";
import * as path from "path";
import * as fs from "fs";
import { DaemonClient } from "./daemonClient";
import { VisualTreeProvider } from "./visualTreeProvider";
import { registerCommands } from "./commands";

let daemonClient: DaemonClient | undefined;
let visualTreeProvider: VisualTreeProvider | undefined;

export async function activate(context: vscode.ExtensionContext): Promise<void> {
  const sessionActive = vscode.commands.executeCommand("setContext", "xamlviber.sessionActive", false);

  // Try to discover and connect to the daemon facade
  try {
    const [endpoint, token] = await discoverFacadeToken();
    if (endpoint && token) {
      daemonClient = new DaemonClient(endpoint, token);
      await daemonClient.connect();

      // Set session active context
      await vscode.commands.executeCommand("setContext", "xamlviber.sessionActive", true);

      // Initialize tree provider
      visualTreeProvider = new VisualTreeProvider(daemonClient);
      vscode.window.registerTreeDataProvider("xamlviber.visualTree", visualTreeProvider);

      // Register commands
      registerCommands(context, daemonClient, visualTreeProvider);

      vscode.window.showInformationMessage("XAMLViber connected to daemon");
    }
  } catch (error) {
    // Silent fail on discovery; user can manually connect
  }

  // Register the connect command (always available)
  context.subscriptions.push(
    vscode.commands.registerCommand("xamlviber.connect", async () => {
      try {
        const endpoint = await vscode.window.showInputBox({
          prompt: "XAMLViber daemon endpoint",
          value: "ws://127.0.0.1:9000",
        });

        if (!endpoint) return;

        const token = await vscode.window.showInputBox({
          prompt: "Authentication token",
          password: true,
        });

        if (!token) return;

        if (!daemonClient) {
          daemonClient = new DaemonClient(endpoint, token);
        }

        await daemonClient.connect();
        await vscode.commands.executeCommand("setContext", "xamlviber.sessionActive", true);

        if (!visualTreeProvider) {
          visualTreeProvider = new VisualTreeProvider(daemonClient);
          vscode.window.registerTreeDataProvider("xamlviber.visualTree", visualTreeProvider);
        }

        registerCommands(context, daemonClient, visualTreeProvider);
        vscode.window.showInformationMessage("XAMLViber connected");
      } catch (error) {
        vscode.window.showErrorMessage(`Failed to connect: ${error}`);
      }
    })
  );
}

export async function deactivate(): Promise<void> {
  if (daemonClient) {
    await daemonClient.dispose();
  }
}

async function discoverFacadeToken(): Promise<[string, string] | [undefined, undefined]> {
  const appDataPath = process.env.LOCALAPPDATA || process.env.XDG_DATA_HOME || path.join(process.env.HOME || "", ".local", "share");
  const xamlviberDir = path.join(appDataPath, "XAMLViber");

  if (!fs.existsSync(xamlviberDir)) {
    return [undefined, undefined];
  }

  const files = fs.readdirSync(xamlviberDir);
  const tokenFile = files.find((f) => f.startsWith("session-") && f.endsWith(".json"));

  if (!tokenFile) {
    return [undefined, undefined];
  }

  const filePath = path.join(xamlviberDir, tokenFile);
  const content = fs.readFileSync(filePath, "utf-8");
  const data = JSON.parse(content);

  return [data.endpoint, data.token];
}
