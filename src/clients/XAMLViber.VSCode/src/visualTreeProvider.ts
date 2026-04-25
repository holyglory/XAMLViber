// VS Code TreeDataProvider for the visual tree inspector.

import * as vscode from "vscode";
import { DaemonClient, ToolResult } from "./daemonClient";

export interface VisualElement {
  typeName: string;
  name?: string;
  bounds?: { x: number; y: number; width: number; height: number };
  isVisible?: boolean;
  isEnabled?: boolean;
  children?: VisualElement[];
}

export class VisualTreeItem extends vscode.TreeItem {
  constructor(
    public readonly element: VisualElement,
    public readonly collapsibleState: vscode.TreeItemCollapsibleState
  ) {
    const label = element.name ? `${element.typeName} — ${element.name}` : element.typeName;
    super(label, collapsibleState);

    this.contextValue = "xamlviber.element";

    // Build tooltip with bounds and state
    const boundsStr = element.bounds
      ? `(${element.bounds.x}, ${element.bounds.y}, ${element.bounds.width}x${element.bounds.height})`
      : "(no bounds)";
    const visibilityStr = element.isVisible !== undefined ? (element.isVisible ? "visible" : "hidden") : "unknown";
    const enabledStr = element.isEnabled !== undefined ? (element.isEnabled ? "enabled" : "disabled") : "unknown";

    this.tooltip = `${label}
${boundsStr}
${visibilityStr}, ${enabledStr}`;
  }
}

export class VisualTreeProvider implements vscode.TreeDataProvider<VisualTreeItem> {
  private onDidChangeTreeDataEmitter = new vscode.EventEmitter<VisualTreeItem | undefined>();
  public onDidChangeTreeData = this.onDidChangeTreeDataEmitter.event;

  private root: VisualElement | undefined;

  constructor(private daemonClient: DaemonClient) {}

  getTreeItem(element: VisualTreeItem): vscode.TreeItem {
    return element;
  }

  async getChildren(element?: VisualTreeItem): Promise<VisualTreeItem[]> {
    try {
      if (!element) {
        // Root: call get_visual_tree tool
        const result = (await this.daemonClient.callTool("get_visual_tree", {})) as ToolResult;
        if (result.isError) {
          console.error("get_visual_tree error:", result.content);
          return [];
        }

        this.root = result.content as VisualElement;
        if (!this.root || !this.root.children) {
          return [];
        }

        return this.root.children.map((child) => this.elementToItem(child));
      }

      // Return children of the given element
      if (!element.element.children) {
        return [];
      }

      return element.element.children.map((child) => this.elementToItem(child));
    } catch (error) {
      console.error("Error fetching visual tree:", error);
      return [];
    }
  }

  refresh(): void {
    this.onDidChangeTreeDataEmitter.fire(undefined);
  }

  private elementToItem(element: VisualElement): VisualTreeItem {
    const hasChildren = element.children && element.children.length > 0;
    const collapsibleState = hasChildren
      ? vscode.TreeItemCollapsibleState.Collapsed
      : vscode.TreeItemCollapsibleState.None;

    return new VisualTreeItem(element, collapsibleState);
  }
}
