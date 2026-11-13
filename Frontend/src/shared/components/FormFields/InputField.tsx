interface InputFieldProps 
extends React.InputHTMLAttributes<HTMLInputElement> {
    label: string;
    name: string;
    type?: string;
    value: string;
    error: string | null;
    placeholder?: string;
    icon?: React.ReactNode;
    handleChange?: (value: string) => void;
}
const InputField = ({ label, name, type = 'text', value, error = null, placeholder, icon, handleChange, ...props }: InputFieldProps) => {

    return (
        <div>
            <label htmlFor={name} className="block text-xs font-semibold text-gray-700 uppercase tracking-wider mb-1">
                {label}
            </label>
            <div className="relative">
                {icon && (
                    <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none text-gray-400">
                        {icon}
                    </div>
                )}
                <input
                    type={type}
                    id={name}
                    onChange={(e) => {
                        handleChange?.(e.target.value);
                    }}
                    value={value}
                    placeholder={placeholder}
                    className={`w-full pl-9 pr-3 py-2 border rounded-lg outline-none text-sm transition ${error ? "border-red-500 bg-red-50/30" : "border-gray-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                    {...props}
                />
            </div>
            {error && <p className="mt-1 text-xs text-red-500">{error}</p>}
        </div>
    )
}
export default InputField;