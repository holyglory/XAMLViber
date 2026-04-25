// Thin MCP client that connects to the XAMLViber daemon's facade endpoint.

import WebSocket from "ws";

export interface ToolResult {
  content: unknown;
  isError: boolean;
}

export interface ToolDefinition {
  name: string;
  description: string;
  inputSchema: unknown;
}

export class DaemonClient {
  private ws: WebSocket | undefined;
  private endpoint: string;
  private token: string;
  private nextId = 1;
  private pendingRequests = new Map<string, { resolve: (v: unknown) => void; reject: (e: unknown) => void }>();

  constructor(endpoint: string, token: string) {
    this.endpoint = endpoint;
    this.token = token;
  }

  async connect(): Promise<void> {
    return new Promise((resolve, reject) => {
      try {
        this.ws = new WebSocket(this.endpoint, {
          headers: {
            Authorization: `Bearer ${this.token}`,
          },
        });

        this.ws.onopen = () => {
          resolve();
        };

        this.ws.onmessage = (event: WebSocket.MessageEvent) => {
          try {
            const message = JSON.parse(event.data as string);
            const { id } = message;

            if (id && this.pendingRequests.has(id)) {
              const pending = this.pendingRequests.get(id)!;
              this.pendingRequests.delete(id);

              if (message.error) {
                pending.reject(new Error(message.error));
              } else {
                pending.resolve(message.result);
              }
            }
          } catch (error) {
            console.error("Failed to parse message", error);
          }
        };

        this.ws.onerror = (event: WebSocket.Event) => {
          reject(new Error("WebSocket error"));
        };
      } catch (error) {
        reject(error);
      }
    });
  }

  async callTool(name: string, args: unknown): Promise<ToolResult> {
    if (!this.ws || this.ws.readyState !== WebSocket.OPEN) {
      throw new Error("Not connected");
    }

    const id = String(this.nextId++);
    const message = {
      jsonrpc: "2.0",
      id,
      method: "tools/call",
      params: {
        name,
        arguments: args,
      },
    };

    return new Promise((resolve, reject) => {
      this.pendingRequests.set(id, {
        resolve: (v) => resolve(v as ToolResult),
        reject,
      });

      try {
        this.ws!.send(JSON.stringify(message));
      } catch (error) {
        this.pendingRequests.delete(id);
        reject(error);
      }
    });
  }

  async listTools(): Promise<ToolDefinition[]> {
    if (!this.ws || this.ws.readyState !== WebSocket.OPEN) {
      throw new Error("Not connected");
    }

    const id = String(this.nextId++);
    const message = {
      jsonrpc: "2.0",
      id,
      method: "tools/list",
    };

    return new Promise((resolve, reject) => {
      this.pendingRequests.set(id, {
        resolve: (v) => resolve((v as { tools: ToolDefinition[] }).tools),
        reject,
      });

      try {
        this.ws!.send(JSON.stringify(message));
      } catch (error) {
        this.pendingRequests.delete(id);
        reject(error);
      }
    });
  }

  async dispose(): Promise<void> {
    if (this.ws) {
      this.ws.close();
      this.ws = undefined;
    }
  }
}
