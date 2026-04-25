// Command handlers for XAMLViber VS Code extension.

import * as vscode from "vscode";
import * as fs from "fs";
import * as path from "path";
import * as os from "os";
import { DaemonClient, ToolResult } from "./daemonClient";
import { VisualTreeProvider } from "./visualTreeProvider";

export function registerCommands(
  context: vscode.ExtensionContext,
  daemonClient: DaemonClient,
  visualTreeProvider: VisualTreeProvider
): void {
  // Show Visual Tree command
  context.subscriptions.push(
    vscode.commands.registerCommand("xamlviber.showVisualTree", async () => {
      try {
        await vscode.commands.executeCommand("xamlviber.visualTree.focus");
      } catch (error) {
        vscode.window.showErrorMessage(`Failed to show visual tree: ${error}`);
      }
    })
  );

  // Refresh Tree command
  context.subscriptions.push(
    vscode.commands.registerCommand("xamlviber.refreshTree", async () => {
      try {
        visualTreeProvider.refresh();
        vscode.window.showInformationMessage("Visual tree refreshed");
      } catch (error) {
        vscode.window.showErrorMessage(`Failed to refresh tree: ${error}`);
      }
    })
  );

  // Screenshot command
  context.subscriptions.push(
    vscode.commands.registerCommand("xamlviber.screenshot", async () => {
      try {
        const result = (await daemonClient.callTool("screenshot", {})) as ToolResult;

        if (result.isError) {
          vscode.window.showErrorMessage(`Screenshot failed: ${result.content}`);
          return;
        }

        // Assume result.content is base64-encoded PNG
        const pngData = result.content as string;
        const buffer = Buffer.from(pngData, "base64");

        // Save to temp file
        const tempDir = os.tmpdir();
        const timestamp = new Date().toISOString().replace(/[:.]/g, "-");
        const tempPath = path.join(tempDir, `xamlviber-screenshot-${timestamp}.png`);

        fs.writeFileSync(tempPath, buffer);

        // Open in editor
        const uri = vscode.Uri.file(tempPath);
        await vscode.commands.executeCommand("vscode.open", uri);

        vscode.window.showInformationMessage(`Screenshot saved to ${tempPath}`);
      } catch (error) {
        vscode.window.showErrorMessage(`Failed to capture screenshot: ${error}`);
      }
    })
  );
}
