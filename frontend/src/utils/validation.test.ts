import { describe, expect, it } from 'vitest'
import { displayNameError, emailError, passwordError } from './validation'

describe('validaciones de formularios', () => {
  it('valida datos requeridos y límites de perfil', () => {
    expect(emailError('')).not.toBe('')
    expect(emailError('invalid')).not.toBe('')
    expect(emailError('usuario@example.test')).toBe('')
    expect(displayNameError(' ')).not.toBe('')
    expect(displayNameError('a'.repeat(201))).not.toBe('')
  })
  it('rechaza contraseñas débiles o fuera del límite sin recortar su contenido', () => {
    expect(passwordError('')).not.toBe('')
    expect(passwordError('a'.repeat(12))).not.toBe('')
    expect(passwordError('a'.repeat(129))).not.toBe('')
    expect(passwordError(crypto.randomUUID() + '!aA9')).toBe('')
  })
})
