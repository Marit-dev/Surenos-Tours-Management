export const emailError = (value: string) => {
  const email = value.trim()
  if (!email) return 'Escribe el correo electrónico.'
  if (email.length > 254 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) return 'Escribe un correo electrónico válido.'
  return ''
}

export const displayNameError = (value: string) => !value.trim()
  ? 'Escribe el nombre visible.'
  : value.trim().length > 200 ? 'El nombre no puede superar los 200 caracteres.' : ''

export const passwordError = (value: string) => {
  if (!value) return 'Escribe la contraseña.'
  if (value.length < 12 || value.length > 128 || !/[A-Z]/.test(value) || !/[a-z]/.test(value) ||
      !/[0-9]/.test(value) || !/[^a-zA-Z0-9]/.test(value) || new Set(value).size < 4) {
    return 'Usa de 12 a 128 caracteres con mayúscula, minúscula, número y símbolo.'
  }
  return ''
}
