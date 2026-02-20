#pragma once

#include <shobjidl_core.h>

// {E7B9A2C1-4D5E-4F6A-8B9C-1D2E3F4A5B6C}
extern "C" const CLSID CLSID_ConvertToCommand;

class ConvertToCommand : public IExplorerCommand, public IObjectWithSelection
{
public:
    ConvertToCommand();
    ~ConvertToCommand();

    // IUnknown
    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override;
    IFACEMETHODIMP_(ULONG) AddRef() override;
    IFACEMETHODIMP_(ULONG) Release() override;

    // IObjectWithSelection
    IFACEMETHODIMP SetSelection(IShellItemArray* psia) override;
    IFACEMETHODIMP GetSelection(REFIID riid, void** ppv) override;

    // IExplorerCommand
    IFACEMETHODIMP GetTitle(IShellItemArray* psiItemArray, LPWSTR* ppszName) override;
    IFACEMETHODIMP GetIcon(IShellItemArray* psiItemArray, LPWSTR* ppszIcon) override;
    IFACEMETHODIMP GetToolTip(IShellItemArray* psiItemArray, LPWSTR* ppszInfotip) override;
    IFACEMETHODIMP GetCanonicalName(GUID* pguidCommandName) override;
    IFACEMETHODIMP GetState(IShellItemArray* psiItemArray, BOOL fOkToBeSlow, EXPCMDSTATE* pdwFlags) override;
    IFACEMETHODIMP Invoke(IShellItemArray* psiItemArray, IBindCtx* pbc) override;
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* pFlags) override;
    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** ppEnum) override;

    IShellItemArray* GetSelection() const { return m_selection; }

private:
    volatile LONG m_refCount = 1;
    IShellItemArray* m_selection = nullptr;
};

// Class factory
class ConvertToCommandFactory : public IClassFactory
{
public:
    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override;
    IFACEMETHODIMP_(ULONG) AddRef() override;
    IFACEMETHODIMP_(ULONG) Release() override;
    IFACEMETHODIMP CreateInstance(IUnknown* pUnkOuter, REFIID riid, void** ppv) override;
    IFACEMETHODIMP LockServer(BOOL fLock) override;

private:
    volatile LONG m_refCount = 1;
};

void IncrementLockCount();
void DecrementLockCount();
