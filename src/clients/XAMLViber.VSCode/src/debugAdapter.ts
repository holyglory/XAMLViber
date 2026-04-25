// VS Code debug adapter descriptor for XAMLViber.
// This is a placeholder that routes DAP traffic to the daemon's DebugAdapter endpoint.

import * as vscode from "vscode";

export class XAMLViberDebugAdapterDescriptorFactory
  implements vscode.DebugAdapterDescriptorFactory
{
  createDebugAdapterDescriptor(
    session: vscode.DebugSession,
    executable: vscode.DebugAdapterExecutable | undefined
  ): vscode.ProviderResult<vscode.DebugAdapterDescriptor> {
    // Extract endpoint and port from launch config
    const config = session.configuration as Record<string, unknown>;
    const endpoint = (config.endpoint as string) || "ws://127.0.0.1:9000";

    // Parse the endpoint to extract host and port
    const url = new URL(endpoint);
    const host = url.hostname;
    const port = parseInt(url.port) || 9001; // DAP endpoint is typically on a different port

    // Return a server descriptor pointing at the daemon's DAP endpoint
    return new vscode.DebugAdapterServer(port, host);
  }
}
