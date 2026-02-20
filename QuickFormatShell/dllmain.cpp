#include <windows.h>

namespace
{
    volatile long g_lockCount = 0;
}

BOOL APIENTRY DllMain(HMODULE hModule, DWORD reason, LPVOID /*reserved*/)
{
    if (reason == DLL_PROCESS_ATTACH)
        DisableThreadLibraryCalls(hModule);
    return TRUE;
}

extern "C" HRESULT __stdcall DllCanUnloadNow()
{
    return (InterlockedCompareExchange(&g_lockCount, 0, 0) == 0) ? S_OK : S_FALSE;
}

extern "C" typedef HRESULT(__stdcall* pDllGetClassObject)(REFCLSID rclsid, REFIID riid, LPVOID* ppv);

void IncrementLockCount() { InterlockedIncrement(&g_lockCount); }
void DecrementLockCount() { InterlockedDecrement(&g_lockCount); }

// Implemented in ConvertToCommand.cpp
extern "C" HRESULT __stdcall DllGetClassObject(REFCLSID rclsid, REFIID riid, LPVOID* ppv);
