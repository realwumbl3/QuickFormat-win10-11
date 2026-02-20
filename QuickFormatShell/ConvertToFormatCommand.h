#pragma once

#include <shobjidl_core.h>
#include <string>

class ConvertToCommand;

class ConvertToFormatCommand : public IExplorerCommand
{
public:
    ConvertToFormatCommand(ConvertToCommand* parent, const wchar_t* formatName, const wchar_t* formatArg);
    ~ConvertToFormatCommand();

    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override;
    IFACEMETHODIMP_(ULONG) AddRef() override;
    IFACEMETHODIMP_(ULONG) Release() override;

    IFACEMETHODIMP GetTitle(IShellItemArray* psiItemArray, LPWSTR* ppszName) override;
    IFACEMETHODIMP GetIcon(IShellItemArray* psiItemArray, LPWSTR* ppszIcon) override;
    IFACEMETHODIMP GetToolTip(IShellItemArray* psiItemArray, LPWSTR* ppszInfotip) override;
    IFACEMETHODIMP GetCanonicalName(GUID* pguidCommandName) override;
    IFACEMETHODIMP GetState(IShellItemArray* psiItemArray, BOOL fOkToBeSlow, EXPCMDSTATE* pdwFlags) override;
    IFACEMETHODIMP Invoke(IShellItemArray* psiItemArray, IBindCtx* pbc) override;
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* pFlags) override;
    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** ppEnum) override;

    bool InvokeWithSelection(IShellItemArray* selection);

private:
    volatile LONG m_refCount = 1;
    ConvertToCommand* m_parent;
    std::wstring m_formatName;
    std::wstring m_formatArg;
};
