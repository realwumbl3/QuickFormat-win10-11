#include "ConvertToFormatCommand.h"
#include "ConvertToCommand.h"
#include <shlwapi.h>
#include <string>
#include <vector>
#include <new>

#pragma comment(lib, "shlwapi.lib")

ConvertToFormatCommand::ConvertToFormatCommand(ConvertToCommand* parent, const wchar_t* formatName, const wchar_t* formatArg)
    : m_parent(parent), m_formatName(formatName), m_formatArg(formatArg)
{
    if (m_parent) m_parent->AddRef();
}

ConvertToFormatCommand::~ConvertToFormatCommand()
{
    if (m_parent) m_parent->Release();
}

HRESULT ConvertToFormatCommand::QueryInterface(REFIID riid, void** ppv)
{
    if (riid == IID_IUnknown || riid == IID_IExplorerCommand)
    {
        *ppv = static_cast<IExplorerCommand*>(this);
        AddRef();
        return S_OK;
    }
    *ppv = nullptr;
    return E_NOINTERFACE;
}

ULONG ConvertToFormatCommand::AddRef() { return (ULONG)InterlockedIncrement(&m_refCount); }
ULONG ConvertToFormatCommand::Release()
{
    ULONG n = (ULONG)InterlockedDecrement(&m_refCount);
    if (n == 0) delete this;
    return n;
}

HRESULT ConvertToFormatCommand::GetTitle(IShellItemArray* /*psiItemArray*/, LPWSTR* ppszName)
{
    size_t len = (m_formatName.size() + 1) * sizeof(wchar_t);
    *ppszName = (LPWSTR)CoTaskMemAlloc(len);
    if (!*ppszName) return E_OUTOFMEMORY;
    wcscpy_s(*ppszName, m_formatName.size() + 1, m_formatName.c_str());
    return S_OK;
}

HRESULT ConvertToFormatCommand::GetIcon(IShellItemArray* /*psiItemArray*/, LPWSTR* /*ppszIcon*/) { return E_NOTIMPL; }
HRESULT ConvertToFormatCommand::GetToolTip(IShellItemArray* /*psiItemArray*/, LPWSTR* /*ppszInfotip*/) { return E_NOTIMPL; }
HRESULT ConvertToFormatCommand::GetCanonicalName(GUID* /*pguidCommandName*/) { return E_NOTIMPL; }
HRESULT ConvertToFormatCommand::GetState(IShellItemArray* /*psiItemArray*/, BOOL /*fOkToBeSlow*/, EXPCMDSTATE* pdwFlags)
{
    *pdwFlags = ECS_ENABLED;
    return S_OK;
}

HRESULT ConvertToFormatCommand::Invoke(IShellItemArray* psiItemArray, IBindCtx* /*pbc*/)
{
    IShellItemArray* selection = psiItemArray;
    if (!selection && m_parent)
        m_parent->GetSelection(IID_PPV_ARGS(&selection));
    if (!selection) return E_FAIL;
    bool ok = InvokeWithSelection(selection);
    if (selection && !psiItemArray)
        selection->Release();
    return ok ? S_OK : E_FAIL;
}

HRESULT ConvertToFormatCommand::GetFlags(EXPCMDFLAGS* pFlags) { *pFlags = ECF_DEFAULT; return S_OK; }
HRESULT ConvertToFormatCommand::EnumSubCommands(IEnumExplorerCommand** /*ppEnum*/) { return S_FALSE; }

bool ConvertToFormatCommand::InvokeWithSelection(IShellItemArray* selection)
{
    if (!selection || !m_parent) return false;

    DWORD count = 0;
    if (FAILED(selection->GetCount(&count)) || count == 0) return false;

    wchar_t dllPath[MAX_PATH] = {};
    HMODULE hMod = nullptr;
    static const int s_dllMarker = 0;
    if (!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
        (LPCWSTR)&s_dllMarker, &hMod))
        return false;
    if (GetModuleFileNameW(hMod, dllPath, MAX_PATH) == 0) return false;

    std::wstring exePath = dllPath;
    size_t lastSlash = exePath.find_last_of(L"\\/");
    if (lastSlash != std::wstring::npos)
        exePath = exePath.substr(0, lastSlash + 1) + L"QuickFormat.exe";
    else
        exePath = L"QuickFormat.exe";

    std::wstring cmdLine = L"\"" + exePath + L"\"";
    for (DWORD i = 0; i < count; i++)
    {
        IShellItem* item = nullptr;
        if (FAILED(selection->GetItemAt(i, &item)) || !item) continue;
        LPWSTR path = nullptr;
        if (FAILED(item->GetDisplayName(SIGDN_FILESYSPATH, &path)) || !path)
        {
            if (item) item->Release();
            continue;
        }
        cmdLine += L" \"";
        cmdLine += path;
        cmdLine += L"\"";
        CoTaskMemFree(path);
        item->Release();
    }
    cmdLine += L" --format ";
    cmdLine += m_formatArg;

    STARTUPINFOW si = { sizeof(si) };
    PROCESS_INFORMATION pi = {};
    std::vector<wchar_t> cmdCopy(cmdLine.begin(), cmdLine.end());
    cmdCopy.push_back(L'\0');
    BOOL ok = CreateProcessW(nullptr, cmdCopy.data(), nullptr, nullptr, FALSE, 0, nullptr, nullptr, &si, &pi);
    if (ok)
    {
        CloseHandle(pi.hThread);
        CloseHandle(pi.hProcess);
    }
    return ok != FALSE;
}
