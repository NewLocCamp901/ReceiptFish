export function getBrowserDeviceInfo() {
    return {
        userAgent: navigator.userAgent,
        mobileHint: navigator.userAgentData?.mobile ?? null
    };
}

export async function uploadFile(input, uploadUrl, fileName, fileSize, contentType) {
    const file = input.files?.[0];
    if (!file || input.files.length !== 1 || file.name !== fileName ||
        file.size !== fileSize || file.type !== contentType) {
        throw new Error("The selected file changed before upload.");
    }

    if (new URL(uploadUrl).protocol !== "https:") {
        throw new Error("The upload URL must use HTTPS.");
    }

    const response = await fetch(uploadUrl, {
        method: "PUT",
        headers: { "Content-Type": contentType },
        body: file,
        credentials: "omit",
        redirect: "error"
    });
    if (!response.ok) {
        throw new Error("The file transfer failed.");
    }
}
