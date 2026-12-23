export type ButtonAction =
    | "disableNotifyWhenEntryUpdated"
    | "startPluginUpdate"
    | "restartKeePass"
    | "launchLoginEditorFromNotification";

export interface Button {
    label: string;
    action?: ButtonAction;
    id?: string;
    tooltip?: string;
    values?: { [id: string]: string };
}
