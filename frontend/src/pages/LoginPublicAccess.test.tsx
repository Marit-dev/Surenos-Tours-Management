// @vitest-environment jsdom
import { act } from 'react'
import { createRoot } from 'react-dom/client'
import type { Root } from 'react-dom/client'
import { MemoryRouter } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import LoginPage from './LoginPage'
import { api } from '../services/api'

const { login } = vi.hoisted(() => ({ login: vi.fn() }))
vi.mock('../hooks/useAuth', () => ({ useAuth: () => ({ user: null, reason: null, login }) }))
vi.mock('../services/api', () => ({ api: { request: vi.fn() }, messageOf: () => 'Error de acceso' }))
let root: Root, container: HTMLDivElement
const publicPassword = crypto.randomUUID() + '!aA9'
beforeEach(() => { vi.resetAllMocks(); Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); container = document.createElement('div'); document.body.append(container); root = createRoot(container) })
afterEach(async () => { await act(async () => root.unmount()); container.remove() })
async function render() { await act(async () => root.render(<MemoryRouter><LoginPage /></MemoryRouter>)) }
async function click(text: string) { const button = [...container.querySelectorAll('button')].find(b => b.textContent === text)!; await act(async () => button.click()) }
describe('acceso académico en el login', () => {
  it('no muestra credenciales ni enlaces ficticios cuando el servidor los deshabilita', async () => {
    vi.mocked(api.request).mockResolvedValue({ demonstration: null, contacts: [] }); await render()
    expect(container.textContent).not.toContain('Acceso de demostración'); expect(container.textContent).not.toContain('Comunícate con nosotros')
  })
  it('rellena el formulario sin iniciar sesión automáticamente y usa el flujo habitual al enviarlo', async () => {
    vi.mocked(api.request).mockResolvedValue({ demonstration: { email: 'visitor@example.test', password: publicPassword }, contacts: [] }); await render()
    await click('Utilizar credenciales de prueba')
    expect((container.querySelector('#login-email') as HTMLInputElement).value).toBe('visitor@example.test')
    expect((container.querySelector('#login-password') as HTMLInputElement).value).toBe(publicPassword); expect(login).not.toHaveBeenCalled()
    await act(async () => container.querySelector('form')!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true })))
    expect(login).toHaveBeenCalledWith('visitor@example.test', publicPassword)
  })
  it('copia únicamente las credenciales públicas solicitadas por el visitante', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined); Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText } })
    vi.mocked(api.request).mockResolvedValue({ demonstration: { email: 'visitor@example.test', password: publicPassword }, contacts: [] }); await render(); await click('Copiar credenciales')
    expect(writeText).toHaveBeenCalledWith(`Correo: visitor@example.test\nContraseña: ${publicPassword}`); expect(container.textContent).toContain('Credenciales copiadas.')
  })
  it('una indisponibilidad de la configuración opcional no impide el formulario normal', async () => {
    vi.mocked(api.request).mockRejectedValue(new Error('offline')); await render(); expect(container.querySelector('form')).not.toBeNull(); expect(container.textContent).not.toContain('Acceso de demostración')
  })
})
